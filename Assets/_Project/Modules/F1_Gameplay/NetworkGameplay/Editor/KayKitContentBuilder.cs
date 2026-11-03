// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PanicKitchen.Item;
using PanicKitchen.LocalObjectSpawner;
using UnityEditor;
using UnityEngine;
using Part = PanicKitchen.Network.Gameplay.EditorTools.KayKitVisualSwapper.Part;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Dựng (idempotent) data Chương 1 "Farmhouse Bistro" từ KayKit: IngredientSO + prefab network (raw/chopped),
    /// crate Onion/Potato, stage plated (sinh tự động từ mọi tập con của công thức), DishSO, PlatedVisualSet, icon (bake từ model).
    /// Chưa đụng WorldSO/LevelSO/DefaultNetworkPrefabs ngoài việc đăng ký prefab mới — việc nối vào level thuộc Phase 4.
    /// Menu: PanicKitchen/KayKit/Build Content
    /// </summary>
    public static class KayKitContentBuilder
    {
        const string HoldablePrefabDir = "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/Ingredient/Prefab/";
        const string IngredientDataDir = "Assets/_Project/Modules/F3_ItemData/Data/Ingredient/";
        const string DishDataDir = "Assets/_Project/Modules/F3_ItemData/Data/Dish/";
        const string PlatedDir = DishDataDir + "PlatedKK/";
        const string IconDir = "Assets/_Project/Modules/F3_ItemData/Data/IconKK/";
        const string WorldDir = "Assets/_Project/Modules/F3_ItemData/Data/World/";
        const string CrateDir = "Assets/_Project/Modules/F2_RuntimeEntities/Stations/IngredientCrate/Prefab/Variants/";

        const float K = KayKitVisualSwapper.ItemScale;

        class IngDef
        {
            public string id, name, raw, chopped, crate;
            public Color color;
            public bool chop, cook;
            public float chopT = 1f, cookT = 5f;
            public float scale = 1f;   // nhân với ItemScale — cân kích thước giữa các nguyên liệu (mesh KayKit không đồng cỡ)
        }

        static readonly IngDef[] Ingredients =
        {
            new IngDef { id = "lettuce", scale = 1.2f, name = "Lettuce", color = new Color(.45f, .8f, .3f), raw = "food_ingredient_lettuce", chopped = "food_ingredient_lettuce_chopped", crate = "crate_lettuce", chop = true },
            new IngDef { id = "tomato", scale = 1.4f, name = "Tomato", color = new Color(.85f, .2f, .15f), raw = "food_ingredient_tomato", chopped = "food_ingredient_tomato_slices", crate = "crate_tomatoes", chop = true },
            new IngDef { id = "carrot", scale = 0.8f, name = "Carrot", color = new Color(.95f, .55f, .1f), raw = "food_ingredient_carrot", chopped = "food_ingredient_carrot_chopped", crate = "crate_carrots", chop = true, cook = true, cookT = 6f },
            new IngDef { id = "onion", scale = 1.2f, name = "Onion", color = new Color(.9f, .8f, .6f), raw = "food_ingredient_onion", chopped = "food_ingredient_onion_chopped", crate = "crate_onions", chop = true, cook = true, cookT = 6f },
            new IngDef { id = "potato", scale = 1.3f, name = "Potato", color = new Color(.85f, .7f, .4f), raw = "food_ingredient_potato", chopped = "food_ingredient_potato_chopped", crate = "crate_potatoes", chop = true, cook = true, cookT = 6f },
            new IngDef { id = "cheese", name = "Cheese", color = new Color(1f, .85f, .3f), raw = "food_ingredient_cheese", chopped = "food_ingredient_cheese_slice", crate = "crate_cheese", chop = true },
            new IngDef { id = "bun", scale = 1.3f, name = "Bun", color = new Color(.9f, .65f, .3f), raw = "food_ingredient_bun", crate = "crate_buns" },
            // Không có model steak chín: thịt = steak (raw) → patty (chopped) → patty chín khi nấu.
            new IngDef { id = "meat", scale = 1.1f, name = "Meat", color = new Color(.75f, .3f, .25f), raw = "food_ingredient_steak", chopped = "food_ingredient_burger_uncooked", crate = "crate_steak", chop = true, cook = true, chopT = 2f, cookT = 8f },
        };

        // Món: ingredient:state (R raw, C chopped, K cooked). kind quyết định cách bày stage.
        class DishDef { public string id, name; public int score; public float limit; public string kind; public string[] items; }

        static readonly DishDef[] Dishes =
        {
            new DishDef { id = "burger_plain", name = "Plain Burger", score = 110, limit = 70, kind = "burger", items = new[] { "bun:R", "meat:K" } },
            new DishDef { id = "burger_cheese", name = "Cheese Burger", score = 150, limit = 80, kind = "burger", items = new[] { "bun:R", "meat:K", "cheese:C" } },
            new DishDef { id = "salad_garden", name = "Garden Salad", score = 100, limit = 70, kind = "salad", items = new[] { "lettuce:C", "tomato:C", "carrot:C" } },
            new DishDef { id = "stew_beef", name = "Beef Stew", score = 200, limit = 100, kind = "stew", items = new[] { "meat:K", "potato:K", "carrot:K", "onion:K" } },
        };

        // ingredient:state → fbx hiển thị riêng lẻ trên đĩa (salad / nhân burger)
        static readonly Dictionary<string, string> OnPlate = new Dictionary<string, string>
        {
            { "meat:K", "food_ingredient_burger_cooked" },
            { "cheese:C", "food_ingredient_cheese_slice" },
            { "lettuce:C", "food_ingredient_lettuce_chopped" },
            { "tomato:C", "food_ingredient_tomato_slices" },
            { "carrot:C", "food_ingredient_carrot_chopped" },
        };

        [MenuItem("PanicKitchen/KayKit/Build Content")]
        public static void Build()
        {
            KayKitVisualSwapper.EnsureMaterials();
            foreach (string d in new[] { PlatedDir, IconDir, WorldDir }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();

            var soById = new Dictionary<string, IngredientSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:IngredientSO"))
            {
                var so = AssetDatabase.LoadAssetAtPath<IngredientSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (so != null) soById[so.IngredientId] = so;
            }
            foreach (IngDef d in Ingredients) soById[d.id] = EnsureIngredient(d);
            foreach (IngDef d in Ingredients) EnsureCrate(d, soById[d.id]);
            AddToIngredientDatabase(soById);

            // Stage plated: mọi tập con khác rỗng của từng món, dedupe theo khoá (burger → salad → stew).
            var stages = new Dictionary<string, (string kind, string[] items)>();
            foreach (DishDef dish in Dishes)
                foreach (string[] subset in Subsets(dish.items))
                {
                    string key = KeyOf(subset);
                    if (!stages.ContainsKey(key)) stages[key] = (dish.kind, subset);
                }

            var set = EnsureAsset<PlatedVisualSetSO>(WorldDir + "PlatedVisualSet_Farmhouse.asset");
            set.stages.Clear();
            var wrapByKey = new Dictionary<string, Dish>();
            foreach (var kv in stages)
            {
                Dish wrap = EnsureStageWrapper(kv.Key, kv.Value.kind, kv.Value.items);
                wrapByKey[kv.Key] = wrap;
                var stage = new PlatedVisualSetSO.PlatedStage { label = kv.Key, visual = wrap };
                foreach (string it in kv.Value.items) stage.set.Add(Req(it, soById));
                set.stages.Add(stage);
            }
            EditorUtility.SetDirty(set);

            var dishSos = new List<DishSO>();
            foreach (DishDef d in Dishes)
            {
                var dish = EnsureAsset<DishSO>(DishDataDir + "Dish_" + d.id + ".asset");
                dish.DishID = d.id;
                dish.DishName = d.name;
                dish.BaseScore = d.score;
                dish.OrderTimeLimit = d.limit;
                dish.CookTime = 0;
                dish.DishPrefab = wrapByKey[KeyOf(d.items)];
                dish.requiredIngredients = d.items.Select(i => Req(i, soById)).ToList();
                EditorUtility.SetDirty(dish);
                dishSos.Add(dish);
            }
            AddToDishDatabase(dishSos);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Icon sau khi asset đã lưu: bake từ model.
            foreach (IngDef d in Ingredients)
            {
                var so = soById[d.id];
                so.Icon = BakeIcon(IconDir + "Ing_" + d.name + ".png", Fbx(d.raw));
                EditorUtility.SetDirty(so);
            }
            foreach (DishDef d in Dishes)
            {
                var so = dishSos.First(x => x.DishID == d.id);
                so.DishIcon = BakeIcon(IconDir + "Dish_" + d.id + ".png", so.DishPrefab.gameObject);
                EditorUtility.SetDirty(so);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[KayKitContentBuilder] Xong: {Ingredients.Length} nguyên liệu, {stages.Count} stage plated, {Dishes.Length} món.");
        }

        // ---------- Helpers ----------
        static GameObject Fbx(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(KayKitVisualSwapper.FbxDir + name + ".fbx");

        static PreparationState StateOf(char c) => c == 'R' ? PreparationState.Raw : c == 'C' ? PreparationState.Chopped : PreparationState.Cooked;

        static IngredientRequirement Req(string item, Dictionary<string, IngredientSO> soById)
        {
            string[] p = item.Split(':');
            return new IngredientRequirement { ingredient = soById[p[0]], requiredState = StateOf(p[1][0]) };
        }

        static string KeyOf(string[] items) => string.Join("+", items.OrderBy(x => x)).Replace(':', '_');

        static IEnumerable<string[]> Subsets(string[] items)
        {
            for (int mask = 1; mask < (1 << items.Length); mask++)
                yield return items.Where((_, i) => (mask & (1 << i)) != 0).ToArray();
        }

        static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        // ---------- Ingredient ----------
        static IngredientSO EnsureIngredient(IngDef d)
        {
            var so = EnsureAsset<IngredientSO>(IngredientDataDir + d.name + ".asset");
            so.IngredientId = d.id;
            so.ingredientName = d.name;
            so.Color = d.color;
            so.canBeChopped = d.chop;
            so.canBeCooked = d.cook;
            so.defaultChopTime = d.chopT;
            so.defaultCookTime = d.cookT;
            so.rawPrefab = EnsureHoldable(so, d.name, d.raw, true, d.scale);
            so.choppedPrefab = d.chop ? EnsureHoldable(so, d.name + "_Chopped", d.chopped, false, d.scale) : null;
            so.cookedPrefab = d.cook ? so.choppedPrefab : null;
            so.burntPrefab = null;
            EditorUtility.SetDirty(so);
            return so;
        }

        // Clone Tomato.prefab (đã có NetworkObject/Adapter/Canvas thái) rồi thay visual con bằng mesh KayKit.
        static GameObject EnsureHoldable(IngredientSO so, string assetName, string fbxName, bool raw, float scale)
        {
            string dst = HoldablePrefabDir + assetName + ".prefab";
            if (!File.Exists(dst) && !AssetDatabase.CopyAsset(HoldablePrefabDir + "Tomato.prefab", dst))
            {
                Debug.LogError("Không copy được Tomato.prefab → " + dst);
                return null;
            }
            var fbx = Fbx(fbxName);
            if (fbx == null) { Debug.LogError("Thiếu fbx KayKit: " + fbxName); return null; }

            GameObject root = PrefabUtility.LoadPrefabContents(dst);
            try
            {
                root.name = assetName;
                foreach (string n in new[] { "__AssetPackVisual", KayKitVisualSwapper.NewVisual })
                {
                    Transform old = root.transform.Find(n);
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                }

                var holder = new GameObject(KayKitVisualSwapper.NewVisual).transform;
                holder.SetParent(root.transform, false);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, holder);
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                KayKitVisualSwapper.ApplyMaterial(inst);
                holder.localScale = Vector3.one * K * scale;
                CenterBottom(holder, root.transform);

                var sObj = new SerializedObject(root.GetComponent<IngredientNetworkAdapter>());
                sObj.FindProperty("_data").objectReferenceValue = so;
                sObj.FindProperty("_itemState").enumValueIndex = (int)(raw ? PreparationState.Raw : PreparationState.Chopped);
                sObj.ApplyModifiedPropertiesWithoutUndo();
                KayKitVisualSwapper.ClearHighlightTargets(root);
                PrefabUtility.SaveAsPrefabAsset(root, dst);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(dst);
            NetworkPrefabRegistration.EnsureRegistered(prefab, out _);
            return prefab;
        }

        // Căn tâm XZ về gốc của root, đáy về y của root (root trong prefab contents có thể không nằm ở gốc tọa độ).
        static void CenterBottom(Transform holder, Transform root)
        {
            Bounds? b = KayKitVisualSwapper.RendererBounds(holder);
            if (!b.HasValue) return;
            holder.position += new Vector3(root.position.x - b.Value.center.x, root.position.y - b.Value.min.y, root.position.z - b.Value.center.z);
        }

        // ---------- Crate ----------
        static void EnsureCrate(IngDef d, IngredientSO so)
        {
            string dst = CrateDir + "IngredientCrate_" + d.name + ".prefab";
            if (!File.Exists(dst))
            {
                if (!AssetDatabase.CopyAsset(CrateDir + "IngredientCrate_Tomato.prefab", dst)) { Debug.LogError("Không copy được crate → " + dst); return; }
                GameObject root = PrefabUtility.LoadPrefabContents(dst);
                try
                {
                    root.name = "IngredientCrate_" + d.name;
                    PrefabUtility.SaveAsPrefabAsset(root, dst);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            GameObject r2 = PrefabUtility.LoadPrefabContents(dst);
            try
            {
                var crate = r2.GetComponentInChildren<PanicKitchen.Stations.IngredientCrate>(true);
                var crateObj = new SerializedObject(crate);
                crateObj.FindProperty("_ingredientData").objectReferenceValue = so;
                crateObj.ApplyModifiedPropertiesWithoutUndo();

                var icon = r2.GetComponentInChildren<PanicKitchen.Stations.IngredientCrateIcon>(true);
                if (icon != null)
                {
                    var iconObj = new SerializedObject(icon);
                    iconObj.FindProperty("_iconOverride").objectReferenceValue = null;
                    iconObj.ApplyModifiedPropertiesWithoutUndo();
                    icon.Refresh();
                }
                PrefabUtility.SaveAsPrefabAsset(r2, dst);
            }
            finally { PrefabUtility.UnloadPrefabContents(r2); }

            // Visual crate đúng loại (fit theo footprint visual đang có — copy từ Tomato nên đã đúng kích thước).
            KayKitVisualSwapper.SwapOne(dst, 0, new Part(d.crate));
            NetworkPrefabRegistration.EnsureRegistered(AssetDatabase.LoadAssetAtPath<GameObject>(dst), out _);
        }

        // ---------- Stage plated ----------
        // Wrapper local (Dish + LocalPoolableObject). Chỉ chứa phần đồ ăn — đĩa là Plate prefab bên dưới, y=0 = mặt đĩa.
        static Dish EnsureStageWrapper(string key, string kind, string[] items)
        {
            string dst = PlatedDir + "Plated_" + key + ".prefab";
            var go = new GameObject("Plated_" + key);
            var holder = new GameObject("Visual").transform;
            holder.SetParent(go.transform, false);

            if (kind == "stew")
                Place(holder, "food_stew", 0, 0, 0, 0.9f);
            else if (kind == "burger")
                BuildBurger(holder, items);
            else
                BuildSalad(holder, items);

            holder.localScale = Vector3.one * KayKitVisualSwapper.PlateScale;
            go.AddComponent<Dish>();
            go.AddComponent<LocalPoolableObject>();
            var saved = PrefabUtility.SaveAsPrefabAsset(go, dst);
            Object.DestroyImmediate(go);
            return saved.GetComponent<Dish>();
        }

        static void BuildBurger(Transform holder, string[] items)
        {
            float y = Place(holder, "food_ingredient_bun_bottom", 0, 0, 0, 0.7f);
            foreach (string it in items)
            {
                if (it == "bun:R") continue;
                y = Place(holder, OnPlate[it], 0, 0, y, 0.8f);
            }
            Place(holder, "food_ingredient_bun_top", 0, 0, y, 0.7f);
        }

        static void BuildSalad(Transform holder, string[] items)
        {
            var sorted = items.OrderBy(x => x).ToArray();
            int n = sorted.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 pos = n == 1 ? Vector2.zero
                    : n == 2 ? new Vector2(i == 0 ? -0.26f : 0.26f, 0)
                    : 0.27f * new Vector2(Mathf.Cos((90 + i * 120) * Mathf.Deg2Rad), Mathf.Sin((90 + i * 120) * Mathf.Deg2Rad));
                Place(holder, OnPlate[sorted[i]], pos.x, pos.y, 0, n == 1 ? 0.7f : 0.48f);
            }
        }

        // Đặt fbx: co nhỏ (không phóng) để XZ ≤ maxExtent, tâm tại (cx,cz), đáy tại baseY. Trả về đỉnh y mới (đơn vị KayKit).
        static float Place(Transform holder, string fbxName, float cx, float cz, float baseY, float maxExtent)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(Fbx(fbxName), holder);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            KayKitVisualSwapper.ApplyMaterial(inst);

            Bounds b = KayKitVisualSwapper.RendererBounds(inst.transform).Value;
            float s = Mathf.Min(1f, maxExtent / Mathf.Max(b.size.x, b.size.z));
            inst.transform.localScale = Vector3.one * s;
            b = KayKitVisualSwapper.RendererBounds(inst.transform).Value;
            inst.transform.position += new Vector3(cx - b.center.x, baseY - b.min.y, cz - b.center.z);
            return Mathf.Max(KayKitVisualSwapper.RendererBounds(inst.transform).Value.max.y, baseY + 0.03f);
        }

        // ---------- Icon ----------
        static Sprite BakeIcon(string path, GameObject source)
        {
            const int size = 256;
            var pr = new PreviewRenderUtility();
            try
            {
                pr.camera.clearFlags = CameraClearFlags.SolidColor;
                pr.camera.backgroundColor = new Color(0, 0, 0, 0);
                pr.camera.fieldOfView = 25;
                pr.ambientColor = new Color(.65f, .65f, .65f);
                pr.lights[0].intensity = 1.1f;
                pr.lights[0].transform.rotation = Quaternion.Euler(45, -30, 0);
                pr.lights[1].intensity = 0.5f;

                var inst = Object.Instantiate(source);
                foreach (var c in inst.GetComponentsInChildren<Canvas>(true)) c.gameObject.SetActive(false);
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                    if (r.sharedMaterial == null) r.enabled = false;
                // Dish/ingredient prefab đã có scale K trong holder; chỉ cần khung theo bounds.
                inst.transform.position = Vector3.zero;
                Bounds b = KayKitVisualSwapper.RendererBounds(inst.transform) ?? new Bounds(Vector3.zero, Vector3.one);
                pr.AddSingleGO(inst);

                float radius = b.extents.magnitude;
                Vector3 dir = new Vector3(0, 0.55f, -1f).normalized;
                pr.camera.transform.position = b.center + dir * (radius / Mathf.Sin(pr.camera.fieldOfView * 0.5f * Mathf.Deg2Rad)) * 1.3f;
                pr.camera.transform.LookAt(b.center);
                pr.camera.nearClipPlane = 0.01f;
                pr.camera.farClipPlane = 100f;

                pr.BeginPreview(new Rect(0, 0, size, size), GUIStyle.none);
                pr.camera.Render();
                var rt = (RenderTexture)pr.EndPreview();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(inst);
            }
            finally { pr.Cleanup(); }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp.textureType != TextureImporterType.Sprite || !imp.alphaIsTransparency)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---------- Databases ----------
        static void AddToIngredientDatabase(Dictionary<string, IngredientSO> soById)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:IngredientDatabaseSO"))
            {
                var db = AssetDatabase.LoadAssetAtPath<IngredientDatabaseSO>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var so in soById.Values)
                    if (!db.Ingredients.Contains(so)) db.Ingredients.Add(so);
                EditorUtility.SetDirty(db);
            }
        }

        static void AddToDishDatabase(List<DishSO> dishes)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:DishDatabaseSO"))
            {
                var db = AssetDatabase.LoadAssetAtPath<DishDatabaseSO>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var d in dishes)
                    if (!db._dishes.Contains(d)) db._dishes.Add(d);
                EditorUtility.SetDirty(db);
            }
        }
    }
}
