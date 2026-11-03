// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using System.IO;
using PanicKitchen.Item;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Dựng (idempotent) Tutorial + 5 level World 1: layout prefab sinh từ lưới ký tự, environment prefab,
    /// LevelSO, gắn vào WorldSO và LevelDatabase. Cần chạy "World 1/Build Content" trước.
    /// Menu: PanicKitchen/World 1/Build Levels
    ///
    /// Quy ước lưới (hàng 0 = phía sau/gần quầy giao, cột giữa = tâm map; người chơi spawn quanh gốc tọa độ nên
    /// vùng giữa luôn để trống):
    ///   . trống   # CounterTop   c ChoppingBoard   S Stove(+Pot)   KK Sink(2 ô)   P PlateStation   DD Delivery(2 ô)   T TrashCan
    ///   l Lettuce   t Tomato   u Cucumber   b Bun   m Meat   h Cheese  (crate)
    /// </summary>
    public static class World1LevelBuilder
    {
        const string LevelDir = "Assets/_Project/Modules/F3_ItemData/Data/Level/";
        const string LayoutDir = LevelDir + "Prefab/";
        const string WorldDir = "Assets/_Project/Modules/F3_ItemData/Data/World/";
        const string DishDir = "Assets/_Project/Modules/F3_ItemData/Data/Dish/";
        const string PotPath = "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/Pot/Prefab/Pot.prefab";
        const string FloorPath = "Assets/Overcooked2_SelectedAssets/00_Shared/Kitchen/prefabs/shared_kitchen/floor_tiled_blue_01.prefab";
        const string ReusedLevel1Path = "Assets/Resources/Levels/Level_1.asset";

        const float Cell = 1.55f;
        const float CenterZ = 0.5f;

        class LevelDef
        {
            public string file, id, name;
            public int order;
            public float duration;
            public int orders, one, two, three;
            public bool tutorial;
            public string[] dishes;
            public string[] grid;
        }

        static readonly LevelDef[] Levels =
        {
            new LevelDef
            {
                file = "Level_Tutorial", id = "tutorial", name = "Tutorial", order = 1, duration = 300, orders = 1, one = 80, two = 160, three = 240, tutorial = true,
                dishes = new[] { "salad_lt", "burger_plain" },
                grid = new[]
                {
                    "##DD#P#KK##",
                    "t.........#",
                    "l.........S",
                    "#.........#",
                    "b.........#",
                    "m.........T",
                    "###c#c#####",
                }
            },
            new LevelDef
            {
                file = "Level_W1_1", id = "w1_1", name = "Level 1", order = 1, duration = 150, orders = 2, one = 100, two = 220, three = 340,
                dishes = new[] { "salad_lt", "salad_ltc" },
                grid = new[]
                {
                    "##DD#P#KK##",
                    "l.........#",
                    "t.........#",
                    "u.........c",
                    "#.........c",
                    "#.........T",
                    "###########",
                }
            },
            new LevelDef
            {
                file = "Level_W1_2", id = "w1_2", name = "Level 2", order = 2, duration = 150, orders = 2, one = 140, two = 280, three = 420,
                dishes = new[] { "burger_plain", "salad_lt" },
                grid = new[]
                {
                    "#P#DD#KK###",
                    "b.........#",
                    "m.........S",
                    "l.........#",
                    "t.........c",
                    "#.........c",
                    "####T######",
                }
            },
            new LevelDef
            {
                file = "Level_W1_3", id = "w1_3", name = "Level 3", order = 3, duration = 165, orders = 3, one = 200, two = 380, three = 560,
                dishes = new[] { "salad_lt", "burger_plain", "burger_cheese" },
                grid = new[]
                {
                    "#DD#P#KK###",
                    "b.........#",
                    "m..#####..S",
                    "h.........S",
                    "l.........#",
                    "t.........c",
                    "###T###c###",
                }
            },
            new LevelDef
            {
                file = "Level_W1_4", id = "w1_4", name = "Level 4", order = 4, duration = 180, orders = 3, one = 280, two = 520, three = 760,
                dishes = new[] { "salad_lt", "salad_ltc", "burger_plain", "burger_cheese", "burger_cheese_lettuce" },
                grid = new[]
                {
                    "##DD#P#KK####",
                    "b...........#",
                    "m...#####...S",
                    "h...........S",
                    "l...........#",
                    "t...#####...c",
                    "u...........c",
                    "####T##c#####",
                }
            },
            new LevelDef
            {
                file = "Level_W1_5", id = "w1_5", name = "Level 5", order = 5, duration = 180, orders = 4, one = 360, two = 640, three = 920,
                dishes = new[] { "salad_lt", "salad_ltc", "burger_plain", "burger_cheese", "burger_cheese_lettuce" },
                grid = new[]
                {
                    "#P#KK##DD####",
                    "b...........S",
                    "m...........S",
                    "h....###....#",
                    "l...........c",
                    "t...........c",
                    "u...........#",
                    "####T##c#####",
                }
            },
        };

        static readonly Dictionary<char, string> StationByChar = new Dictionary<char, string>
        {
            { '#', "CounterTop" }, { 'c', "ChoppingBoard" }, { 'S', "StoveStation" }, { 'K', "SinkStation" },
            { 'P', "PlateStation" }, { 'D', "DeliveryCounter_scale" }, { 'T', "TrashCan" },
            { 'l', "IngredientCrate_Lettuce" }, { 't', "IngredientCrate_Tomato" }, { 'u', "IngredientCrate_Cucumber" },
            { 'b', "IngredientCrate_Bun" }, { 'm', "IngredientCrate_Meat" }, { 'h', "IngredientCrate_Cheese" },
        };

        [MenuItem("PanicKitchen/World 1/Build Levels")]
        public static void Build()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldSO>(WorldDir + "World_Burger.asset");
            if (world == null)
            {
                Debug.LogError("[World1LevelBuilder] Chưa có World_Burger — chạy 'PanicKitchen/World 1/Build Content' trước.");
                return;
            }

            Directory.CreateDirectory(LayoutDir);
            world.environmentPrefab = EnsureEnvironment();

            var stationLookup = BuildStationLookup();
            var thumbnail = AssetDatabase.LoadAssetAtPath<LevelSO>(LevelDir + "Level_MechanicTest.asset")?.thumbnail;
            var built = new List<LevelSO>();

            foreach (LevelDef def in Levels)
            {
                GameObject layout = EnsureLayout(def, stationLookup);
                if (layout == null) continue;

                string path = def.id == "w1_1" && File.Exists(ReusedLevel1Path) ? ReusedLevel1Path : LevelDir + def.file + ".asset";
                var level = AssetDatabase.LoadAssetAtPath<LevelSO>(path);
                if (level == null)
                {
                    level = ScriptableObject.CreateInstance<LevelSO>();
                    AssetDatabase.CreateAsset(level, path);
                }

                level.ID = def.id;
                level.levelName = def.name;
                level.levelDuration = def.duration;
                level.PlateBeDirty = true;
                level.isDebug = false;
                level.isTutorial = def.tutorial;
                level.world = world;
                level.levelPrefab = layout;
                level.thumbnail = thumbnail != null ? thumbnail : level.thumbnail;
                level.oneStarScore = def.one;
                level.twoStarScore = def.two;
                level.threeStarScore = def.three;
                level.unlockOrder = def.order;
                level.MaxConcurrentOrders = def.orders;
                level.availableRecipes = new List<DishSO>();
                foreach (string dishId in def.dishes)
                    level.availableRecipes.Add(AssetDatabase.LoadAssetAtPath<DishSO>(DishDir + "Dish_" + dishId + ".asset"));
                EditorUtility.SetDirty(level);
                built.Add(level);
            }

            world.levels = new List<LevelSO>(built);
            var mechanic = AssetDatabase.LoadAssetAtPath<LevelSO>(LevelDir + "Level_MechanicTest.asset");
            if (mechanic != null) mechanic.world = world;
            EditorUtility.SetDirty(world);

            UpdateLevelDatabase(built, mechanic);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[World1LevelBuilder] Xong {built.Count} level (Tutorial + World 1). Chạy 'Kiểm tra tất cả layout' để validate.");
        }

        static GameObject EnsureEnvironment()
        {
            string path = WorldDir + "Env_World_Burger.prefab";
            var floor = AssetDatabase.LoadAssetAtPath<GameObject>(FloorPath);
            var root = new GameObject("Env_World_Burger");
            var tiles = new GameObject("Floor");
            tiles.transform.SetParent(root.transform, false);

            // Pivot của prefab sàn lệch khỏi tâm mesh → đo tâm bounds ở gốc rồi bù.
            var probe = (GameObject)PrefabUtility.InstantiatePrefab(floor);
            probe.transform.position = Vector3.zero;
            Vector3 centerOffset = RendererBounds(probe).center;
            Vector3 tileSize = RendererBounds(probe).size;
            Object.DestroyImmediate(probe);
            float step = Mathf.Max(0.5f, tileSize.x);

            for (int ix = -6; ix <= 6; ix++)
            {
                for (int iz = -4; iz <= 6; iz++)
                {
                    var tile = (GameObject)PrefabUtility.InstantiatePrefab(floor, tiles.transform);
                    foreach (var c in tile.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                    tile.transform.position = new Vector3(ix * step, 0.02f, iz * step + 1f) - new Vector3(centerOffset.x, 0f, centerOffset.z);
                }
            }

            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        static Bounds RendererBounds(GameObject go)
        {
            var b = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        static Dictionary<string, NetworkObject> BuildStationLookup()
        {
            var map = new Dictionary<string, NetworkObject>();
            foreach (var list in NetworkPrefabRegistration.FindAllLists())
            {
                foreach (var np in list.PrefabList)
                {
                    if (np.Prefab == null) continue;
                    var no = np.Prefab.GetComponent<NetworkObject>();
                    if (no != null) map[np.Prefab.name] = no;
                }
            }
            return map;
        }

        static GameObject EnsureLayout(LevelDef def, Dictionary<string, NetworkObject> lookup)
        {
            string path = LayoutDir + "Layout_" + def.file.Substring("Level_".Length) + ".prefab";
            var pot = AssetDatabase.LoadAssetAtPath<GameObject>(PotPath);

            int rows = def.grid.Length;
            int cols = def.grid[0].Length;
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));

            for (int r = 0; r < rows; r++)
            {
                string line = def.grid[r];
                if (line.Length != cols)
                {
                    Debug.LogError($"[World1LevelBuilder] {def.id}: hàng {r} dài {line.Length} ≠ {cols}.");
                    Object.DestroyImmediate(root);
                    return null;
                }

                for (int c = 0; c < cols; c++)
                {
                    char ch = line[c];
                    if (ch == '.') continue;

                    // Station 2 ô (K, D): chỉ tạo ở ô đầu, đặt ở trung điểm.
                    float colF = c;
                    if (ch == 'K' || ch == 'D')
                    {
                        if (c > 0 && line[c - 1] == ch) continue;
                        colF = c + 0.5f;
                    }

                    if (!StationByChar.TryGetValue(ch, out string stationName) || !lookup.TryGetValue(stationName, out NetworkObject prefab))
                    {
                        Debug.LogError($"[World1LevelBuilder] {def.id}: ký tự '{ch}' / station '{stationName}' chưa đăng ký.");
                        continue;
                    }

                    var go = new GameObject($"{stationName}_{r}_{c}");
                    go.transform.SetParent(root.transform, false);
                    go.transform.position = new Vector3((colF - (cols - 1) * 0.5f) * Cell, 0.5f, CenterZ + ((rows - 1) * 0.5f - r) * Cell);

                    var anchor = go.AddComponent<LevelAnchor>();
                    var so = new SerializedObject(anchor);
                    so.FindProperty("_stationPrefab").objectReferenceValue = prefab;
                    if (ch == 'S') so.FindProperty("_initialItemPrefab").objectReferenceValue = pot;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        static void UpdateLevelDatabase(List<LevelSO> built, LevelSO mechanic)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDatabaseSO"))
            {
                var db = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid));
                var so = new SerializedObject(db);
                var chapters = so.FindProperty("chapters");
                chapters.ClearArray();
                chapters.InsertArrayElementAtIndex(0);
                var chapter = chapters.GetArrayElementAtIndex(0);
                chapter.FindPropertyRelative("chapterName").stringValue = "WORLD 1  BURGER BISTRO";
                var levels = chapter.FindPropertyRelative("levels");
                levels.ClearArray();
                var all = new List<LevelSO>(built);
                if (mechanic != null) all.Add(mechanic);
                for (int i = 0; i < all.Count; i++)
                {
                    levels.InsertArrayElementAtIndex(i);
                    levels.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(db);
            }
        }
    }
}
