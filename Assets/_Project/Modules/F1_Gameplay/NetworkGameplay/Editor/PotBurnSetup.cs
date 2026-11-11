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

                var so = new SerializedObject(cookLogic);
                so.FindProperty("_burnWarningIcon").objectReferenceValue = rt;
                so.ApplyModifiedPropertiesWithoutUndo();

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
            EditorUtility.SetDirty(config);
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
