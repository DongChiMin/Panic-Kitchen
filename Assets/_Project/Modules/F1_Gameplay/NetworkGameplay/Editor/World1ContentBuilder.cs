// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using System.IO;
using PanicKitchen.Item;
using PanicKitchen.LocalObjectSpawner;
using PanicKitchen.Network.Gameplay;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Dựng (idempotent) data World 1 từ asset Overcooked: IngredientSO + prefab network,
    /// wrapper prefab plated, PlatedVisualSetSO, DishSO, WorldSO. Chạy lại không tạo trùng.
    /// Menu: PanicKitchen/World 1/Build Content
    /// </summary>
    public static class World1ContentBuilder
    {
        const string OC = "Assets/Overcooked2_SelectedAssets/";
        const string FoodPrefabs = OC + "00_Shared/Food_Base/prefabs/ingredients/";
        const string FoodMeshes = OC + "00_Shared/Food_Base/models/ingredients/meshes/";
        const string PlatedBase = OC + "00_Shared/Food_Base/prefabs/plated/";
        const string PlatedBurger = OC + "01_World_Burger/prefabs/plated/";
        const string Meals = OC + "01_World_Burger/prefabs/meals/";
        const string IngIcons = OC + "00_Shared/Food_Base/gui/icons/ingredients/";
        const string RecipeIcons = OC + "01_World_Burger/gui/icons/recipes/";

        const string HoldablePrefabDir = "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/Ingredient/Prefab/";
        const string IngredientDataDir = "Assets/_Project/Modules/F3_ItemData/Data/Ingredient/";
        const string DishDataDir = "Assets/_Project/Modules/F3_ItemData/Data/Dish/";
        const string PlatedWrapDir = DishDataDir + "Plated/";
        const string WorldDir = "Assets/_Project/Modules/F3_ItemData/Data/World/";

        class IngDef
        {
            public string id, name, icon, raw, chopped;
            public Color color;
            public bool chop, cook;
            public float chopT = 1f, cookT = 5f;
        }

        static readonly IngDef[] Ingredients =
        {
            new IngDef { id = "lettuce", name = "Lettuce", color = new Color(.45f, .8f, .3f), icon = "Lettuce_Icon.png", raw = FoodPrefabs + "Lettuce.prefab", chopped = FoodPrefabs + "ChoppedLettuce.prefab", chop = true },
            new IngDef { id = "cucumber", name = "Cucumber", color = new Color(.3f, .7f, .3f), icon = "Wildcard_Icon.png", raw = FoodPrefabs + "Cucumber.prefab", chopped = FoodPrefabs + "ChoppedCucumber.prefab", chop = true },
            new IngDef { id = "bun", name = "Bun", color = new Color(.9f, .65f, .3f), icon = "Bun_Icon.png", raw = FoodPrefabs + "ingredients_bun_01.prefab" },
            new IngDef { id = "meat", name = "Meat", color = new Color(.75f, .3f, .25f), icon = "Meat_Icon.png", raw = FoodPrefabs + "ingredients_meat_01.prefab", chopped = FoodMeshes + "m_ingredients_meat_burger_01.prefab", chop = true, cook = true, chopT = 2f, cookT = 8f },
            new IngDef { id = "cheese", name = "Cheese", color = new Color(1f, .85f, .3f), icon = "Cheese_Icon.png", raw = FoodPrefabs + "ingredients_cheese_01.prefab", chopped = FoodMeshes + "m_ingredients_cheese_sliced_01.prefab", chop = true },
        };

        // Stage: nhãn, prefab OC, các nguyên liệu. Bun=Raw, Meat=Cooked, còn lại=Chopped.
        class StageDef { public string label, src; public string[] ids; }
        static StageDef S(string label, string src, params string[] ids) => new StageDef { label = label, src = src, ids = ids };

        static readonly StageDef[] Stages =
        {
            // món hoàn chỉnh (recipe_*)
            S("Salad_LT", Meals + "recipe_lettuce_tomato_01.prefab", "lettuce", "tomato"),
            S("Salad_LTC", Meals + "recipe_lettuce_tomato_cucumber_01.prefab", "lettuce", "tomato", "cucumber"),
            S("Burger_Plain", Meals + "recipe_plainburger_01.prefab", "bun", "meat"),
            S("Burger_Cheese", Meals + "recipe_cheeseburger_01.prefab", "bun", "meat", "cheese"),
            S("Burger_CheeseLettuce", Meals + "recipe_cheese_lettuce_burger_01.prefab", "bun", "meat", "cheese", "lettuce"),
            // bước trung gian
            S("Bun", PlatedBase + "plated_bun_01.prefab", "bun"),
            S("Lettuce", PlatedBase + "plated_lettuce_01.prefab", "lettuce"),
            S("Meat", PlatedBase + "plated_meat_01.prefab", "meat"),
            S("Tomato", PlatedBase + "plated_tomato_01.prefab", "tomato"),
            S("Cucumber", PlatedBase + "plated_cucumber_01.prefab", "cucumber"),
            S("Cheese", PlatedBase + "Plated_Cheese.prefab", "cheese"),
            S("Bun_Cheese", PlatedBurger + "Plated_Bun_Cheese.prefab", "bun", "cheese"),
            S("Bun_Lettuce", PlatedBurger + "Plated_Bun_Lettuce.prefab", "bun", "lettuce"),
            S("Bun_Tomato", PlatedBurger + "Plated_Bun_Tomato.prefab", "bun", "tomato"),
            S("Cheese_Lettuce", PlatedBurger + "Plated_Cheese_Lettuce.prefab", "cheese", "lettuce"),
            S("Lettuce_Cucumber", PlatedBurger + "Plated_Lettuce_Cucumber.prefab", "lettuce", "cucumber"),
            S("Cucumber_Tomato", PlatedBurger + "plated_cucumber_tomato_01.prefab", "cucumber", "tomato"),
            S("Meat_Cheese", PlatedBurger + "Plated_Meat_Cheese.prefab", "meat", "cheese"),
            S("Meat_Lettuce", PlatedBurger + "Plated_Meat_Lettuce.prefab", "meat", "lettuce"),
            S("Meat_Tomato", PlatedBurger + "Plated_Meat_Tomato.prefab", "meat", "tomato"),
            S("Bun_Meat_Lettuce", PlatedBurger + "Plated_Bun_Meat_Lettuce.prefab", "bun", "meat", "lettuce"),
            S("Bun_Meat_Tomato", PlatedBurger + "Plated_Bun_Meat_Tomato.prefab", "bun", "meat", "tomato"),
            S("Meat_Cheese_Lettuce", PlatedBurger + "Plated_Meat_Cheese_Lettuce.prefab", "meat", "cheese", "lettuce"),
            S("Meat_Tomato_Lettuce", PlatedBurger + "Plated_Meat_Tomato_Lettuce.prefab", "meat", "tomato", "lettuce"),
        };

        class DishDef { public string id, name, icon, stage; public int score; public float limit; public string[] ids; }

        static readonly DishDef[] Dishes =
        {
            new DishDef { id = "salad_lt", name = "Lettuce Tomato Salad", icon = "ui_lettucetomatosalad_01.png", score = 80, limit = 60, stage = "Salad_LT", ids = new[] { "lettuce", "tomato" } },
            new DishDef { id = "salad_ltc", name = "Garden Salad", icon = "ui_lettucetomatocucumbersalad_01.png", score = 120, limit = 70, stage = "Salad_LTC", ids = new[] { "lettuce", "tomato", "cucumber" } },
            new DishDef { id = "burger_plain", name = "Plain Burger", icon = "ui_plainburger_01.png", score = 100, limit = 70, stage = "Burger_Plain", ids = new[] { "bun", "meat" } },
            new DishDef { id = "burger_cheese", name = "Cheese Burger", icon = "ui_cheeseburger_01.png", score = 140, limit = 80, stage = "Burger_Cheese", ids = new[] { "bun", "meat", "cheese" } },
            new DishDef { id = "burger_cheese_lettuce", name = "Cheese Lettuce Burger", icon = "ui_cheeseburgerlettuce_01.png", score = 180, limit = 90, stage = "Burger_CheeseLettuce", ids = new[] { "bun", "meat", "cheese", "lettuce" } },
        };

        [MenuItem("PanicKitchen/World 1/Build Content")]
        public static void Build()
        {
            Directory.CreateDirectory(IngredientDataDir);
            Directory.CreateDirectory(PlatedWrapDir);
            Directory.CreateDirectory(WorldDir);
            AssetDatabase.Refresh();

            var soById = new Dictionary<string, IngredientSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:IngredientSO"))
            {
                var so = AssetDatabase.LoadAssetAtPath<IngredientSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (so != null) soById[so.IngredientId] = so;
            }
            foreach (IngDef d in Ingredients) soById[d.id] = EnsureIngredient(d);
            foreach (IngDef d in Ingredients) EnsureCrate(soById[d.id]);
            AddToIngredientDatabase(soById);

            var wrapByLabel = new Dictionary<string, Dish>();
            foreach (StageDef s in Stages) wrapByLabel[s.label] = EnsureStageWrapper(s);

            var set = EnsureAsset<PlatedVisualSetSO>(WorldDir + "PlatedVisualSet_Burger.asset");
            set.stages.Clear();
            foreach (StageDef s in Stages)
            {
                var stage = new PlatedVisualSetSO.PlatedStage { label = s.label, visual = wrapByLabel[s.label] };
                foreach (string id in s.ids)
                    stage.set.Add(new IngredientRequirement { ingredient = soById[id], requiredState = StateFor(id) });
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
                dish.DishIcon = AssetDatabase.LoadAssetAtPath<Sprite>(RecipeIcons + d.icon);
                dish.DishPrefab = wrapByLabel[d.stage];
                dish.requiredIngredients = new List<IngredientRequirement>();
                foreach (string id in d.ids)
                    dish.requiredIngredients.Add(new IngredientRequirement { ingredient = soById[id], requiredState = StateFor(id) });
                EditorUtility.SetDirty(dish);
                dishSos.Add(dish);
            }
            AddToDishDatabase(dishSos);

            var world = EnsureAsset<WorldSO>(WorldDir + "World_Burger.asset");
            world.ID = "world_burger";
            world.worldName = "Burger Bistro";
            world.platedVisualSet = set;
            EditorUtility.SetDirty(world);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[World1ContentBuilder] Xong: {Ingredients.Length} nguyên liệu, {Stages.Length} stage plated, {Dishes.Length} món, 1 world.");
        }

        static PreparationState StateFor(string id) =>
            id == "bun" ? PreparationState.Raw : id == "meat" ? PreparationState.Cooked : PreparationState.Chopped;

        static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static IngredientSO EnsureIngredient(IngDef d)
        {
            var so = EnsureAsset<IngredientSO>(IngredientDataDir + d.name + ".asset");
            so.IngredientId = d.id;
            so.ingredientName = d.name;
            so.Color = d.color;
            // Wildcard = icon tạm (pack không có icon riêng, vd Cucumber): không ghi đè icon tự render sau đó.
            if (so.Icon == null || d.icon != "Wildcard_Icon.png")
                so.Icon = AssetDatabase.LoadAssetAtPath<Sprite>(IngIcons + d.icon);
            so.canBeChopped = d.chop;
            so.canBeCooked = d.cook;
            so.defaultChopTime = d.chopT;
            so.defaultCookTime = d.cookT;
            so.rawPrefab = EnsureHoldable(so, d.name, d.raw, true);
            so.choppedPrefab = d.chop ? EnsureHoldable(so, d.name + "_Chopped", d.chopped, false) : null;
            so.cookedPrefab = d.cook ? so.choppedPrefab : null;
            EditorUtility.SetDirty(so);
            return so;
        }

        // Clone Tomato.prefab (đã có NetworkObject/Adapter/Canvas thái) rồi thay visual con.
        static GameObject EnsureHoldable(IngredientSO so, string assetName, string ocPath, bool raw)
        {
            string dst = HoldablePrefabDir + assetName + ".prefab";
            if (!File.Exists(dst) && !AssetDatabase.CopyAsset(HoldablePrefabDir + "Tomato.prefab", dst))
            {
                Debug.LogError("Không copy được Tomato.prefab → " + dst);
                return null;
            }

            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ocPath);
            if (src == null)
            {
                Debug.LogError("Thiếu asset OC: " + ocPath);
                return null;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(dst);
            try
            {
                root.name = assetName;
                Transform old = root.transform.Find("__AssetPackVisual");
                if (old != null) Object.DestroyImmediate(old.gameObject);

                var vis = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
                vis.name = "__AssetPackVisual";
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.identity;
                vis.transform.localScale = Vector3.one;
                // Collider của visual asset pack không bị tắt khi cầm → đẩy người chơi; chỉ giữ collider ở root.
                foreach (var extra in vis.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(extra);

                foreach (var smr in vis.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    bool sliced = smr.name.ToLower().Contains("sliced");
                    smr.gameObject.SetActive(raw ? !sliced : sliced);
                }

                var sObj = new SerializedObject(root.GetComponent<IngredientNetworkAdapter>());
                sObj.FindProperty("_data").objectReferenceValue = so;
                sObj.FindProperty("_itemState").enumValueIndex = (int)(raw ? PreparationState.Raw : PreparationState.Chopped);
                sObj.ApplyModifiedPropertiesWithoutUndo();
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

        const string CrateDir = "Assets/_Project/Modules/F2_RuntimeEntities/Stations/IngredientCrate/Prefab/Variants/";

        // Variant crate theo nguyên liệu: copy IngredientCrate_Tomato (đã có icon component) rồi đổi data.
        static void EnsureCrate(IngredientSO so)
        {
            string dst = CrateDir + "IngredientCrate_" + so.ingredientName + ".prefab";
            if (!File.Exists(dst) && !AssetDatabase.CopyAsset(CrateDir + "IngredientCrate_Tomato.prefab", dst))
            {
                Debug.LogError("Không copy được crate → " + dst);
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(dst);
            try
            {
                root.name = "IngredientCrate_" + so.ingredientName;
                var crate = root.GetComponentInChildren<PanicKitchen.Stations.IngredientCrate>(true);
                var crateObj = new SerializedObject(crate);
                crateObj.FindProperty("_ingredientData").objectReferenceValue = so;
                crateObj.ApplyModifiedPropertiesWithoutUndo();

                var icon = root.GetComponentInChildren<PanicKitchen.Stations.IngredientCrateIcon>(true);
                if (icon != null)
                {
                    var iconObj = new SerializedObject(icon);
                    iconObj.FindProperty("_iconOverride").objectReferenceValue = null;
                    iconObj.ApplyModifiedPropertiesWithoutUndo();
                    icon.Refresh();
                }
                PrefabUtility.SaveAsPrefabAsset(root, dst);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            NetworkPrefabRegistration.EnsureRegistered(AssetDatabase.LoadAssetAtPath<GameObject>(dst), out _);
        }

        static Dish EnsureStageWrapper(StageDef s)
        {
            string dst = PlatedWrapDir + "Plated_" + s.label + ".prefab";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(s.src);
            if (src == null)
            {
                Debug.LogError("Thiếu asset OC: " + s.src);
                return null;
            }

            var go = new GameObject("Plated_" + s.label);
            var vis = (GameObject)PrefabUtility.InstantiatePrefab(src, go.transform);
            vis.name = "Visual";
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localRotation = Quaternion.identity;
            go.AddComponent<Dish>();
            go.AddComponent<LocalPoolableObject>();
            var saved = PrefabUtility.SaveAsPrefabAsset(go, dst);
            Object.DestroyImmediate(go);
            return saved.GetComponent<Dish>();
        }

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
