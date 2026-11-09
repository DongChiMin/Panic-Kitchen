// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using System.IO;
using PanicKitchen.Item;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Thực đơn World 1 (sashimi, sushi, pasta) — dựng idempotent từ model nguyên liệu Overcooked 2 có sẵn trong project:
    ///   • Nguyên liệu mới: Fish, Prawn, Rice, Seaweed, Pasta → IngredientSO + prefab Raw/Chopped (copy khuôn Tomato, thay visual)
    ///     + crate (copy khuôn IngredientCrate_Tomato) + đăng ký NetworkPrefabs + IngredientDatabase.
    ///   • Món mới (DishSO + icon render) và prefab plated cho MỌI tập con nguyên liệu của món (PlatedVisualSet_Burger).
    /// Menu: PanicKitchen/World 1/Build Menu Content (sashimi, sushi, pasta)
    /// </summary>
    public static class World1MenuBuilder
    {
        const string Data = "Assets/_Project/Modules/F3_ItemData/Data/";
        const string IngDir = Data + "Ingredient/";
        const string DishDir = Data + "Dish/";
        const string PlatedDir = DishDir + "Plated/";
        const string DishIconDir = DishDir + "Icon/";
        const string HoldIngDir = "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/Ingredient/Prefab/";
        const string CrateDir = "Assets/_Project/Modules/F2_RuntimeEntities/Stations/IngredientCrate/Prefab/Variants/";
        const string PlatePath = "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/Plate/Prefab/Plate.prefab";
        const string OcIng = "Assets/Overcooked2_SelectedAssets/00_Shared/Food_Base/prefabs/ingredients/";
        const string OcPlated = "Assets/Overcooked2_SelectedAssets/00_Shared/Food_Base/prefabs/plated/";
        const string OcMat = "Assets/Overcooked2_SelectedAssets/00_Shared/Food_Base/models/ingredients/meshes/materials/";
        const string OcIcon = "Assets/Overcooked2_SelectedAssets/00_Shared/Food_Base/gui/icons/ingredients/";
        const string OcMesh = "Assets/Overcooked2_SelectedAssets/00_Shared/Food_Base/models/ingredients/meshes/";

        class IngDef
        {
            public string asset, id, name, icon, raw, chopped;
            public Color color;
            public bool chop, cook;
            public float chopTime = 1f, cookTime = 8f;
            public Vector3 rawEuler;
        }

        static readonly IngDef[] Ingredients =
        {
            new IngDef { asset = "Fish", id = "fish", name = "Fish", color = new Color(0.95f, 0.55f, 0.45f), icon = "Fish_Icon", raw = OcMesh + "m_ingredients_fish_fillet_01.prefab", chopped = OcIng + "prep_fish_sliced_02.prefab", chop = true, chopTime = 1.5f, rawEuler = new Vector3(90f, 0f, 0f) },
            new IngDef { asset = "Prawn", id = "prawn", name = "Prawn", color = new Color(0.95f, 0.45f, 0.3f), icon = "prawn_Icon", raw = OcIng + "prawn_01.prefab", chopped = OcIng + "prawn_sliced_01.prefab", chop = true, chopTime = 1.5f },
            new IngDef { asset = "Rice", id = "rice", name = "Rice", color = new Color(0.95f, 0.93f, 0.85f), icon = "Rice_Icon", raw = OcIng + "ingredients_rice_01.prefab", cook = true, cookTime = 8f },
            new IngDef { asset = "Seaweed", id = "seaweed", name = "Seaweed", color = new Color(0.25f, 0.5f, 0.3f), icon = "Seaweed_Icon", raw = OcIng + "Seaweed.prefab" },
            new IngDef { asset = "Pasta", id = "pasta", name = "Pasta", color = new Color(0.95f, 0.85f, 0.35f), icon = "pasta_Icon", raw = OcIng + "ingredients_pasta_01.prefab", cook = true, cookTime = 8f },
        };

        class DishDef
        {
            public string id, name;
            public int score;
            public float timeLimit, cookTime;
            public (string ing, PreparationState state)[] parts;
        }

        static readonly DishDef[] Dishes =
        {
            new DishDef { id = "sashimi_fish", name = "Fish Sashimi", score = 40, timeLimit = 50, parts = new[] { ("Fish", PreparationState.Chopped) } },
            new DishDef { id = "sashimi_prawn", name = "Prawn Sashimi", score = 40, timeLimit = 50, parts = new[] { ("Prawn", PreparationState.Chopped) } },
            new DishDef { id = "sushi_fish", name = "Fish Sushi", score = 100, timeLimit = 80, cookTime = 8, parts = new[] { ("Rice", PreparationState.Cooked), ("Seaweed", PreparationState.Raw), ("Fish", PreparationState.Chopped) } },
            new DishDef { id = "sushi_cucumber", name = "Cucumber Sushi", score = 80, timeLimit = 80, cookTime = 8, parts = new[] { ("Rice", PreparationState.Cooked), ("Seaweed", PreparationState.Raw), ("Cucumber", PreparationState.Chopped) } },
            new DishDef { id = "pasta_tomato", name = "Tomato Pasta", score = 120, timeLimit = 90, cookTime = 8, parts = new[] { ("Pasta", PreparationState.Cooked), ("Tomato", PreparationState.Cooked) } },
        };

        [MenuItem("PanicKitchen/World 1/Build Menu Content (sashimi, sushi, pasta)")]
        public static void Build()
        {
            var report = new System.Text.StringBuilder("[World1MenuBuilder]\n");
            var ingDb = AssetDatabase.LoadAssetAtPath<IngredientDatabaseSO>(IngDir + "_Ingredient Database.asset");

            foreach (IngDef def in Ingredients)
            {
                IngredientSO so = EnsureIngredient(def, ingDb);
                EnsureCrate(def, so);
                report.AppendLine("  nguyên liệu " + def.asset);
            }
            EditorUtility.SetDirty(ingDb);
            AssetDatabase.SaveAssets();

            var set = AssetDatabase.LoadAssetAtPath<PlatedVisualSetSO>(Data + "World/PlatedVisualSet_Burger.asset");
            var dishDb = AssetDatabase.LoadMainAssetAtPath(DishDir + "DishDatabase.asset");
            Directory.CreateDirectory(DishIconDir);
            foreach (DishDef def in Dishes)
            {
                EnsureDish(def, set, dishDb);
                report.AppendLine("  món " + def.id);
            }
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log(report.ToString());
        }

        // ───────────────────────── Nguyên liệu ─────────────────────────
        static IngredientSO EnsureIngredient(IngDef def, IngredientDatabaseSO db)
        {
            string soPath = IngDir + def.asset + ".asset";
            var so = AssetDatabase.LoadAssetAtPath<IngredientSO>(soPath);
            if (so == null) { so = ScriptableObject.CreateInstance<IngredientSO>(); AssetDatabase.CreateAsset(so, soPath); }
            so.IngredientId = def.id;
            so.ingredientName = def.name;
            so.Color = def.color;
            so.Icon = AssetDatabase.LoadAssetAtPath<Sprite>(OcIcon + def.icon + ".png");
            so.canBeChopped = def.chop;
            so.canBeCooked = def.cook;
            so.cookware = CookwareType.Pot;
            so.defaultChopTime = def.chopTime;
            so.defaultCookTime = def.cookTime;
            so.rawPrefab = EnsureIngredientPrefab(def.asset, def.raw, def.rawEuler, so, PreparationState.Raw, "Tomato.prefab");
            so.choppedPrefab = def.chopped != null ? EnsureIngredientPrefab(def.asset + "_Chopped", def.chopped, Vector3.zero, so, PreparationState.Chopped, "Tomato_Chopped.prefab") : null;
            so.cookedPrefab = null; // nấu trong nồi rồi đổ thẳng ra đĩa — không cần prefab cầm tay riêng (null → dùng raw)
            so.burntPrefab = null;
            EditorUtility.SetDirty(so);

            if (db != null && !db.Ingredients.Contains(so)) db.Ingredients.Add(so);
            return so;
        }

        // Copy khuôn Tomato (đã đủ component mạng/physics/highlight), thay visual __AssetPackVisual bằng model OC2,
        // co giãn để cùng cỡ + cùng mặt đáy với visual khuôn.
        static GameObject EnsureIngredientPrefab(string name, string visualPath, Vector3 euler, IngredientSO so, PreparationState state, string template)
        {
            string path = HoldIngDir + name + ".prefab";
            if (!File.Exists(path)) AssetDatabase.CopyAsset(HoldIngDir + template, path);

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.name = name;
                Transform holder = root.transform.Find("__AssetPackVisual");
                Bounds target = LocalBounds(root.transform, holder);
                for (int i = holder.childCount - 1; i >= 0; i--) Object.DestroyImmediate(holder.GetChild(i).gameObject);

                var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(visualPath), holder);
                foreach (var c in visual.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                visual.transform.localRotation = Quaternion.Euler(euler);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localScale = Vector3.one;
                Bounds b = LocalBounds(root.transform, holder);
                float k = Mathf.Max(target.size.x, target.size.z) / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z));
                visual.transform.localScale = Vector3.one * k;
                b = LocalBounds(root.transform, holder);
                // holder là con identity của root → toạ độ local của root = toạ độ local của holder.
                visual.transform.localPosition += new Vector3(target.center.x - b.center.x, target.min.y - b.min.y, target.center.z - b.center.z);

                foreach (MonoBehaviour mb in root.GetComponents<MonoBehaviour>())
                {
                    if (mb.GetType().Name != "IngredientNetworkAdapter") continue;
                    var s = new SerializedObject(mb);
                    s.FindProperty("_data").objectReferenceValue = so;
                    s.FindProperty("_itemState").enumValueIndex = (int)state;
                    s.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            RegenerateNetworkHash(asset);
            NetworkPrefabRegistration.EnsureRegistered(asset, out _);
            return asset;
        }

        static void EnsureCrate(IngDef def, IngredientSO so)
        {
            string path = CrateDir + "IngredientCrate_" + def.asset + ".prefab";
            if (!File.Exists(path)) AssetDatabase.CopyAsset(CrateDir + "IngredientCrate_Tomato.prefab", path);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.name = "IngredientCrate_" + def.asset;
                foreach (MonoBehaviour mb in root.GetComponents<MonoBehaviour>())
                {
                    if (mb.GetType().Name != "IngredientCrate") continue;
                    var s = new SerializedObject(mb);
                    s.FindProperty("_ingredientData").objectReferenceValue = so;
                    s.ApplyModifiedPropertiesWithoutUndo();
                }
                var icon = root.transform.Find("__IngredientIcon");
                if (icon != null) icon.GetComponent<SpriteRenderer>().sprite = so.Icon;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            RegenerateNetworkHash(asset);
            NetworkPrefabRegistration.EnsureRegistered(asset, out _);
        }

        // Prefab copy mang theo GlobalObjectIdHash của khuôn → sinh lại theo GUID asset mới để không trùng NetworkPrefab.
        static void RegenerateNetworkHash(GameObject asset)
        {
            var no = asset.GetComponent<Unity.Netcode.NetworkObject>();
            if (no == null) return;
            var m = typeof(Unity.Netcode.NetworkObject).GetMethod("OnValidate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            m?.Invoke(no, null);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        // ───────────────────────── Món ─────────────────────────
        static void EnsureDish(DishDef def, PlatedVisualSetSO set, Object dishDb)
        {
            var parts = new List<IngredientRequirement>();
            foreach (var (ing, state) in def.parts)
                parts.Add(new IngredientRequirement { ingredient = AssetDatabase.LoadAssetAtPath<IngredientSO>(IngDir + ing + ".asset"), requiredState = state });

            // Plated cho mọi tập con (khớp chính xác ở mọi bước ghép, không bị stage cũ cùng cỡ "giành").
            Dish full = null;
            int n = parts.Count;
            for (int mask = 1; mask < (1 << n); mask++)
            {
                var subset = new List<IngredientRequirement>();
                for (int i = 0; i < n; i++) if ((mask & (1 << i)) != 0) subset.Add(parts[i]);
                Dish visual = EnsurePlatedStage(subset, set);
                if (mask == (1 << n) - 1) full = visual;
            }

            string path = DishDir + "Dish_" + def.id + ".asset";
            var dish = AssetDatabase.LoadAssetAtPath<DishSO>(path);
            if (dish == null) { dish = ScriptableObject.CreateInstance<DishSO>(); AssetDatabase.CreateAsset(dish, path); }
            dish.DishID = def.id;
            dish.DishName = def.name;
            dish.BaseScore = def.score;
            dish.CookTime = def.cookTime;
            dish.OrderTimeLimit = def.timeLimit;
            dish.requiredIngredients = parts;
            dish.DishPrefab = full;
            dish.DishIcon = RenderDishIcon(def.id, full != null ? full.gameObject : null);
            EditorUtility.SetDirty(dish);

            var so = new SerializedObject(dishDb);
            var list = so.FindProperty("_dishes");
            bool has = false;
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == dish) has = true;
            if (!has) { list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = dish; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static string Label(List<IngredientRequirement> set)
        {
            var names = new List<string>();
            foreach (var r in set) names.Add(r.ingredient.name);
            return string.Join("_", names);
        }

        static Dish EnsurePlatedStage(List<IngredientRequirement> subset, PlatedVisualSetSO set)
        {
            // Stage có sẵn đúng tập này (vd Cucumber của burger) → dùng lại.
            foreach (var stage in set.stages)
                if (stage.set.Count == subset.Count && PlatedVisualResolver.IsSubset(subset, stage.set)) return stage.visual;

            string label = Label(subset);
            string path = PlatedDir + "Plated_" + label + ".prefab";
            // Tên đã thuộc về stage khác (vd Plated_Tomato = cà chua THÁI của burger) → thêm trạng thái, không ghi đè prefab cũ.
            string taken = path;
            if (set.stages.Exists(s => s.visual != null && AssetDatabase.GetAssetPath(s.visual) == taken))
            {
                label += "_" + subset[subset.Count - 1].requiredState;
                path = PlatedDir + "Plated_" + label + ".prefab";
            }
            if (!File.Exists(path)) AssetDatabase.CopyAsset(PlatedDir + "Plated_Lettuce.prefab", path);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.name = "Plated_" + label;
                for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                bool sushi = subset.Exists(r => r.ingredient.name == "Rice" || r.ingredient.name == "Seaweed");
                foreach (var r in subset) AddPlatedPart(root.transform, r, sushi);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            var visual = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Dish>();
            set.stages.Add(new PlatedVisualSetSO.PlatedStage { label = label, set = new List<IngredientRequirement>(subset), visual = visual });
            return visual;
        }

        // Vị trí tính từ gốc plated (= HoldPoint của đĩa). Sushi: rong biển → cơm → nhân; sashimi: nhân nằm thẳng trên đĩa.
        static void AddPlatedPart(Transform parent, IngredientRequirement r, bool sushi)
        {
            switch (r.ingredient.name)
            {
                case "Fish": Part(parent, OcIng + "prep_fish_sliced_02.prefab", sushi ? 0.13f : 0.03f, sushi ? 0.7f : 0.9f, null); break;
                case "Prawn": Part(parent, OcIng + "prawn_sliced_01.prefab", sushi ? 0.13f : 0f, sushi ? 0.7f : 0.85f, null); break;
                case "Rice": Part(parent, OcPlated + "Plated_Rice.prefab", 0.09f, 0.75f, AssetDatabase.LoadAssetAtPath<Material>(OcMat + "mat_prep_rice_01.mat")); break;
                case "Seaweed": Part(parent, OcPlated + "Plated_Seaweed.prefab", 0.05f, 1f, null); break;
                case "Cucumber": Part(parent, OcIng + "ChoppedCucumber.prefab", 0.17f, 0.7f, null); break;
                case "Pasta": Part(parent, OcIng + "ingredients_pasta_01.prefab", 0.01f, 0.75f, null); break;
                case "Tomato": Part(parent, OcPlated + "plated_tomato_03.prefab", -0.05f, 1.3f, SauceMaterial()); break;
            }
        }

        static void Part(Transform parent, string prefab, float y, float scale, Material fillNull)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab), parent);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.transform.localScale = Vector3.one * scale;
            if (fillNull == null) return;
            // Model OC2 bị strip material ở vài slot (hiện hồng) → gán bù trên instance, không sửa asset OC2.
            foreach (var rend in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = rend.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] == null) mats[i] = fillNull;
                rend.sharedMaterials = mats;
            }
        }

        static Material SauceMaterial() => KayKitStationRework.MarkerMaterial("Mat_TomatoSauce", new Color(0.78f, 0.18f, 0.08f));

        // ───────────────────────── Icon ─────────────────────────
        static Sprite RenderDishIcon(string id, GameObject plated)
        {
            if (plated == null) return null;
            string path = DishIconDir + "Icon_" + id + ".png";
            var plate = AssetDatabase.LoadAssetAtPath<GameObject>(PlatePath);
            Snapshot.Render(path, 256, 256, true, new Vector3(0f, 1.55f, -1.45f), new Vector3(45f, 0f, 0f), 30f, root =>
            {
                var p = Object.Instantiate(plate, root);
                p.transform.localPosition = Vector3.zero; // gốc prefab Plate không ở 0
                foreach (var mb in p.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                foreach (Transform t in p.transform) if (t.name.StartsWith("Canvas")) t.gameObject.SetActive(false);
                var food = Object.Instantiate(plated, root);
                food.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            });
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Bounds LocalBounds(Transform root, Transform under)
        {
            Bounds b = default;
            bool first = true;
            foreach (var r in under.GetComponentsInChildren<Renderer>(true))
            {
                Bounds w = r.bounds;
                Vector3 c = root.InverseTransformPoint(w.center);
                Vector3 s = root.InverseTransformVector(w.size);
                s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                var lb = new Bounds(c, s);
                if (first) { b = lb; first = false; } else b.Encapsulate(lb);
            }
            return b;
        }
    }

    /// <summary>Chụp ảnh PNG (sprite) trong một scene tạm rồi khôi phục bộ scene đang mở. Dùng cho icon món + thumbnail level.</summary>
    public static class Snapshot
    {
        public static void Render(string pngPath, int w, int h, bool transparent, Vector3 camPos, Vector3 camEuler, float fov, System.Action<Transform> build)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                var root = new GameObject("SnapshotRoot");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                root.transform.position = new Vector3(0f, -500f, 0f); // tách xa nội dung scene đang mở
                build(root.transform);

                var lightGo = new GameObject("Light");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, scene);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.1f;
                light.shadows = LightShadows.Soft;
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

                var camGo = new GameObject("Cam");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
                var cam = camGo.AddComponent<Camera>();
                cam.transform.position = root.transform.position + camPos;
                cam.transform.rotation = Quaternion.Euler(camEuler);
                cam.fieldOfView = fov;
                cam.farClipPlane = 300f;
                cam.clearFlags = transparent ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
                cam.backgroundColor = new Color(0, 0, 0, 0);

                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);

                Directory.CreateDirectory(Path.GetDirectoryName(pngPath));
                File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }

            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(pngPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = transparent;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
    }
}
