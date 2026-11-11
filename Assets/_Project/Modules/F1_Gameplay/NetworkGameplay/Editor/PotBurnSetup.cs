// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using PanicKitchen.Feel;
using PanicKitchen.Item;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Dựng (idempotent) phần "cháy" cho nồi/chảo:
    ///  - Thêm icon BurnWarningIcon (dấu !) vào Canvas_ChopProgress của Pot/Pan prefab, gán vào PotCookLogic.
    ///  - Đặt màu chín cho Rice (trắng) / Meat (nâu áp chảo).
    ///  - Thêm cue CookWarning / CookBurnt vào GameFeelConfig nếu thiếu (không đụng các cue khác).
    /// Menu: PanicKitchen/Cooking/Setup Burn Warning.
    /// </summary>
    public static class PotBurnSetup
    {
        const string IconName = "BurnWarningIcon";
        const string IconSpritePath = "Assets/Overcooked2_SelectedAssets/00_Shared/UI/gui/overcooked_legacy/icons/BurnWarning.png";
        const string BurntSpritePath = "Assets/Overcooked2_SelectedAssets/00_Shared/UI/gui/overcooked_legacy/icons/BurntFood.png";
        const string TickSpritePath = "Assets/Overcooked2_SelectedAssets/00_Shared/UI/gui/overcooked_legacy/icons/CookingTick.png";
        const string DoneIconName = "DoneIcon";
        const string SteamName = "CookSteam";
        public const string VfxDir = "Assets/_Project/Modules/F1_Gameplay/Feel/VFX";
        const string ConfigPath = "Assets/Resources/GameFeelConfig.asset";
        const string IngredientDir = "Assets/_Project/Modules/F3_ItemData/Data/Ingredient/";

        static readonly string[] CookwarePrefabs =
        {
            "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/Pot/Prefab/Pot.prefab",
            "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/Pan/Prefab/Pan.prefab",
        };

        [MenuItem("PanicKitchen/Cooking/Setup Burn Warning")]
        public static void Run()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconSpritePath);
            if (sprite == null) { Debug.LogError($"[PotBurnSetup] Không thấy sprite {IconSpritePath}"); return; }

            BuildVfxVariants();
            foreach (string path in CookwarePrefabs) SetupPrefab(path, sprite);

            SetCookedColor("Rice", new Color(1f, 0.99f, 0.95f));
            SetCookedColor("Meat", new Color(0.55f, 0.33f, 0.2f));

            AddFeelCues();
            AssetDatabase.SaveAssets();
            Debug.Log("[PotBurnSetup] Xong.");
        }

        static void SetupPrefab(string path, Sprite sprite)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var cookLogic = root.GetComponent<PotCookLogic>();
                Transform canvas = root.transform.Find("Canvas_ChopProgress");
                Transform progressUI = canvas != null ? canvas.Find("CookProgressUI") : null;
                if (cookLogic == null || canvas == null || progressUI == null)
                {
                    Debug.LogError($"[PotBurnSetup] {path}: thiếu PotCookLogic / Canvas_ChopProgress / CookProgressUI");
                    return;
                }

                Transform existing = canvas.Find(IconName);
                GameObject icon = existing != null ? existing.gameObject : new GameObject(IconName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                icon.transform.SetParent(canvas, false);
                icon.transform.SetAsLastSibling();

                LayoutCookUI(canvas, progressUI);

                // Cùng chỗ với thanh tiến độ (thanh ẩn khi món chín → dấu ! thế chỗ), ngay dưới hàng icon nguyên liệu
                var rt = (RectTransform)icon.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);   // tâm giữa để nhịp đập phồng đều
                rt.anchoredPosition = new Vector2(0f, WarningCenterY);
                rt.sizeDelta = new Vector2(WarningSize, WarningSize);
                rt.localScale = Vector3.one;

                var image = icon.GetComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                icon.SetActive(false);

                // Dấu tick "xong": cùng chỗ với dấu !
                Transform existingDone = canvas.Find(DoneIconName);
                GameObject done = existingDone != null ? existingDone.gameObject : new GameObject(DoneIconName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                done.transform.SetParent(canvas, false);
                done.transform.SetSiblingIndex(icon.transform.GetSiblingIndex());
                var doneRt = (RectTransform)done.transform;
                doneRt.anchorMin = rt.anchorMin; doneRt.anchorMax = rt.anchorMax; doneRt.pivot = rt.pivot;
                doneRt.anchoredPosition = rt.anchoredPosition;
                doneRt.sizeDelta = new Vector2(WarningSize * 0.9f, WarningSize * 0.9f);
                doneRt.localScale = Vector3.one;
                var doneImage = done.GetComponent<Image>();
                doneImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TickSpritePath);
                doneImage.preserveAspect = true;
                doneImage.raycastTarget = false;
                done.SetActive(false);

                var so = new SerializedObject(cookLogic);
                so.FindProperty("_burnWarningIcon").objectReferenceValue = rt;
                so.FindProperty("_doneIcon").objectReferenceValue = doneRt;
                so.ApplyModifiedPropertiesWithoutUndo();

                SetupSteam(root, path.EndsWith("Pan.prefab"));

                // Icon nguyên liệu trên nồi đổi sang "món cháy" khi Burnt
                var carrierUI = canvas.GetComponentInChildren<PanicKitchen.Holdable.IngredientCarrierUI>(true);
                var burntSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BurntSpritePath);
                if (carrierUI != null && burntSprite != null)
                {
                    var uiSo = new SerializedObject(carrierUI);
                    uiSo.FindProperty("_burntSprite").objectReferenceValue = burntSprite;
                    uiSo.ApplyModifiedPropertiesWithoutUndo();
                }
                else Debug.LogWarning($"[PotBurnSetup] {path}: không gán được icon món cháy.");

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[PotBurnSetup] {path}: đã gắn {IconName}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Đơn vị canvas (scale 0.01 → 100 = 1m). Đáy canvas = ngay trên miệng nồi.
        const float BarBottomY = 24f;
        const float BarWidth = 110f;
        const float BarHeight = 24f;
        const float WarningSize = 68f;
        const float WarningCenterY = 40f;
        const int IconsBottomPadding = 70;   // đẩy hàng icon nguyên liệu lên, chừa dải dưới cho thanh/dấu !

        /// <summary>
        /// Xếp lại dải dưới canvas: [thanh tiến độ / dấu !] sát miệng nồi, hàng icon nguyên liệu ngay phía trên.
        /// Trước đây CookProgressUI ở y = -125 (lọt xuống dưới miệng nồi) và Slider scale 0.5 nên vừa lệch vừa nhỏ.
        /// </summary>
        static void LayoutCookUI(Transform canvas, Transform progressUI)
        {
            var progressRt = (RectTransform)progressUI;
            progressRt.anchorMin = progressRt.anchorMax = new Vector2(0.5f, 0f);
            progressRt.pivot = new Vector2(0.5f, 0f);
            progressRt.anchoredPosition = new Vector2(0f, BarBottomY);
            progressRt.sizeDelta = new Vector2(BarWidth, BarHeight);
            progressRt.localScale = Vector3.one;

            Transform slider = progressUI.Find("Slider");
            if (slider != null)
            {
                Stretch((RectTransform)slider, Vector2.zero, Vector2.zero);
                slider.localScale = Vector3.one;

                Transform background = slider.Find("Background");
                if (background != null) Stretch((RectTransform)background, Vector2.zero, Vector2.zero);

                // Fill thụt vào 3px mỗi cạnh để thấy viền nền
                Transform fillArea = slider.Find("Fill Area");
                if (fillArea != null) Stretch((RectTransform)fillArea, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            }

            var grid = canvas.GetComponentInChildren<GridLayoutGroup>(true);
            if (grid != null)
            {
                var padding = grid.padding;
                padding.bottom = IconsBottomPadding;
                grid.padding = padding;
                EditorUtility.SetDirty(grid);
            }
        }

        static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        // ---------- VFX ----------

        /// <summary>Tạo các prefab variant VFX nhẹ hơn từ asset Overcooked (không sửa asset gốc).</summary>
        static void BuildVfxVariants()
        {
            System.IO.Directory.CreateDirectory(VfxDir);

            // Hơi nước nồi: hạt nhỏ, trắng mờ, không có giọt dầu
            MakeVariant("PFX_PotSteam", "PFX_CookSteam", go =>
            {
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.playOnAwake = false;
                    if (ps.gameObject == go)
                    {
                        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
                        main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.6f);
                        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);   // bốc lên (trục Z local = hướng lên)
                        main.startColor = new Color(1f, 1f, 1f, 0.45f);
                        var em = ps.emission; em.rateOverTime = 3f;
                    }
                    else ps.gameObject.SetActive(false);
                }
            });

            // Chảo: hơi nước + lác đác giọt dầu bắn (xèo xèo)
            MakeVariant("PFX_PotSteam", "PFX_PanSizzle", go =>
            {
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.playOnAwake = false;
                    var em = ps.emission;
                    if (ps.gameObject == go)
                    {
                        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.65f);
                        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
                        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                        main.startColor = new Color(1f, 1f, 1f, 0.4f);
                        em.rateOverTime = 3f;
                    }
                    else
                    {
                        ps.gameObject.SetActive(true);
                        em.rateOverTime = 30f;
                        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 3f);
                    }
                }
            });

            // Khi chín: phụt nhẹ một chút thay vì cục khói to
            MakeVariant("PFX_Respawn_Puff", "PFX_CookDonePuff", go =>
            {
                var ps = go.GetComponent<ParticleSystem>();
                var main = ps.main;
                main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
                main.duration = 0.3f;
                var c = main.startColor.color; c.a = 0.7f; main.startColor = c;
                var em = ps.emission; em.rateOverTime = 30f;
            });

            // Cháy: khói xám vừa phải, phun 1.5s rồi tan dần (không bị cắt đột ngột)
            MakeVariant("PFX_FireSmoke", "PFX_BurntSmoke", go =>
            {
                var ps = go.GetComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = false;
                main.duration = 1.5f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
                var em = ps.emission; em.rateOverTime = 10f;
            });
        }

        static void MakeVariant(string sourceName, string variantName, System.Action<GameObject> configure)
        {
            GameObject source = FindAsset<GameObject>(sourceName, "t:Prefab");
            if (source == null) return;

            string path = VfxDir + "/" + variantName + ".prefab";
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                instance.name = variantName;
                configure(instance);
                PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        static void SetupSteam(GameObject root, bool isPan)
        {
            var visual = root.GetComponent<PanicKitchen.Holdable.PotVisual>();
            var steamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VfxDir + "/" + (isPan ? "PFX_PanSizzle" : "PFX_CookSteam") + ".prefab");
            if (visual == null || steamPrefab == null) { Debug.LogWarning("[PotBurnSetup] Không gắn được hơi nước."); return; }

            Transform old = root.transform.Find(SteamName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var steam = (GameObject)PrefabUtility.InstantiatePrefab(steamPrefab, root.transform);
            steam.name = SteamName;
            // Ngay trên miệng nồi/chảo (Pot cao ~0.5, Pan ~0.15)
            steam.transform.localPosition = new Vector3(0f, isPan ? 0.12f : 0.45f, 0f);
            steam.transform.localRotation = Quaternion.Euler(270f, 0f, 0f);

            var so = new SerializedObject(visual);
            so.FindProperty("_steam").objectReferenceValue = steam.GetComponent<ParticleSystem>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetCookedColor(string assetName, Color color)
        {
            var ingredient = AssetDatabase.LoadAssetAtPath<IngredientSO>(IngredientDir + assetName + ".asset");
            if (ingredient == null) { Debug.LogWarning($"[PotBurnSetup] Không thấy ingredient {assetName}"); return; }
            ingredient.cookedColor = color;
            EditorUtility.SetDirty(ingredient);
        }

        static void AddFeelCues()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameFeelConfigSO>(ConfigPath);
            if (config == null) { Debug.LogWarning("[PotBurnSetup] Chưa có GameFeelConfig — chạy PanicKitchen/Game Feel/Build Config."); return; }

            SetCueVfx(config, FeelEvent.CookDone, VfxDir + "/PFX_CookDonePuff.prefab", 1.2f);
            AddCueIfMissing(config, new FeelCue
            {
                name = "CookWarning",
                trigger = FeelEvent.CookWarning,
                volume = 0.55f,
                clips = Clips("CookingWarning"),
                repeatUntilStop = true,
                stopTrigger = FeelEvent.CookWarningStop,
                repeatInterval = 0.7f,
            });
            AddCueIfMissing(config, new FeelCue
            {
                name = "CookBurnt",
                trigger = FeelEvent.CookBurnt,
                volume = 0.8f,
                clips = Clips("FryingPanSizzleStop"),
                vfxPrefab = FindAsset<GameObject>("PFX_FireSmoke", "t:Prefab"),
                vfxLifetime = 3f,
            });
            SetCueVfx(config, FeelEvent.CookBurnt, VfxDir + "/PFX_BurntSmoke.prefab", 4.5f);
            EditorUtility.SetDirty(config);
        }

        static void SetCueVfx(GameFeelConfigSO config, FeelEvent trigger, string prefabPath, float lifetime)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            FeelCue cue = config.cues.Find(c => c.trigger == trigger);
            if (cue == null || prefab == null) return;
            cue.vfxPrefab = prefab;
            cue.vfxLifetime = lifetime;
        }

        static void AddCueIfMissing(GameFeelConfigSO config, FeelCue cue)
        {
            if (config.cues.Exists(c => c.trigger == cue.trigger)) return;
            config.cues.Add(cue);
        }

        static AudioClip[] Clips(string name)
        {
            var clip = FindAsset<AudioClip>(name, "t:AudioClip");
            return clip != null ? new[] { clip } : new AudioClip[0];
        }

        static T FindAsset<T>(string name, string typeFilter) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " " + typeFilter, new[] { "Assets/Overcooked2_SelectedAssets" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<T>(p);
            }
            Debug.LogWarning($"[PotBurnSetup] Không thấy '{name}'.");
            return null;
        }
    }
}
