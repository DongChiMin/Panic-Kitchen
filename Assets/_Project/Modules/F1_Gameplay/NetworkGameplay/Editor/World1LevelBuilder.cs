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
    /// LevelSO, gắn vào WorldSO và LevelDatabase. 
    /// Menu: PanicKitchen/World 1/Build Levels
    ///
    /// Quy ước lưới (hàng 0 = phía sau/gần quầy giao, cột giữa = tâm map; người chơi spawn quanh gốc tọa độ nên
    /// vùng giữa luôn để trống):
    ///   . trống   # CounterTop   q CounterTop spawn đĩa sẵn (test ghép món)   c ChoppingBoard   S Stove(+Pot)   F Stove(+Pan, chảo — dùng cho level có thịt)   KK Sink(2 ô)   P PlateStation   DD Delivery(2 ô)   T TrashCan
    ///   l Lettuce   t Tomato   r Carrot   u Cucumber   b Bun   m Meat   h Cheese  (crate)
    /// </summary>
    public static class World1LevelBuilder
    {
        const string LevelDir = "Assets/_Project/Modules/F3_ItemData/Data/Level/";
        const string LayoutDir = LevelDir + "Prefab/";
        const string WorldDir = "Assets/_Project/Modules/F3_ItemData/Data/World/";
        const string DishDir = "Assets/_Project/Modules/F3_ItemData/Data/Dish/";
        const string PotPath = "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/Pot/Prefab/Pot.prefab";
        const string PanPath = "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/Pan/Prefab/Pan.prefab";
        const string FloorPath = "Assets/Overcooked2_SelectedAssets/00_Shared/Kitchen/prefabs/shared_kitchen/floor_tiled_blue_01.prefab";
        const string ReusedLevel1Path = "Assets/Resources/Levels/Level_1.asset";

        public const float Cell = 1.55f;
        // z của hàng 0 (hàng tường sau, chỉ có DeliveryCounter) — cố định cho mọi level để tường environment dùng chung khớp cửa sổ giao món.
        public const float WallRowZ = 5.15f;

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

        // Hàng 0 = tường sau: chỉ có DeliveryCounter (2 ô giữa, cột (cols-1)/2) + hai đầu cột. Quầy xếp chữ U: cột trái, cột phải, hàng dưới.
        static readonly LevelDef[] Levels =
        {
            new LevelDef
            {
                file = "Level_Tutorial", id = "tutorial", name = "Tutorial", order = 1, duration = 300, orders = 1, one = 80, two = 160, three = 240, tutorial = true,
                dishes = new[] { "salad_lt", "burger_plain" },
                grid = new[]
                {
                    "#....DD...#",
                    "t.........q",
                    "l.........F",
                    "b.........q",
                    "m.........q",
                    "#.........c",
                    "#c#P#KK#T##",
                }
            },
            new LevelDef
            {
                file = "Level_W1_1", id = "w1_1", name = "Level 1", order = 1, duration = 150, orders = 2, one = 100, two = 220, three = 340,
                dishes = new[] { "salad_lt", "salad_ltc" },
                grid = new[]
                {
                    "#....DD...#",
                    "l.........c",
                    "t.........c",
                    "u.........#",
                    "#.........#",
                    "#.........#",
                    "##P##KK#T##",
                }
            },
            new LevelDef
            {
                file = "Level_W1_2", id = "w1_2", name = "Level 2", order = 2, duration = 150, orders = 2, one = 140, two = 280, three = 420,
                dishes = new[] { "burger_plain", "salad_lt" },
                grid = new[]
                {
                    "#....DD...#",
                    "b.........#",
                    "m.........F",
                    "l.........c",
                    "t.........c",
                    "#.........#",
                    "#P#T#KK####",
                }
            },
            new LevelDef
            {
                file = "Level_W1_3", id = "w1_3", name = "Level 3", order = 3, duration = 165, orders = 3, one = 200, two = 380, three = 560,
                dishes = new[] { "salad_lt", "burger_plain", "burger_cheese" },
                grid = new[]
                {
                    "#....DD...#",
                    "b.........#",
                    "m..#####..F",
                    "h.........F",
                    "l.........c",
                    "t.........c",
                    "#P#T#KK####",
                }
            },
            new LevelDef
            {
                file = "Level_W1_4", id = "w1_4", name = "Level 4", order = 4, duration = 180, orders = 3, one = 280, two = 520, three = 760,
                dishes = new[] { "salad_lt", "salad_ltc", "burger_plain", "burger_cheese", "burger_cheese_lettuce" },
                grid = new[]
                {
                    "#.....DD....#",
                    "b...........#",
                    "m...#####...F",
                    "h...........F",
                    "l...........c",
                    "t...........c",
                    "u#P#T#KK#c###",
                }
            },
            new LevelDef
            {
                file = "Level_W1_5", id = "w1_5", name = "Level 5", order = 5, duration = 180, orders = 4, one = 360, two = 640, three = 920,
                dishes = new[] { "salad_lt", "salad_ltc", "burger_plain", "burger_cheese", "burger_cheese_lettuce" },
                grid = new[]
                {
                    "#.....DD....#",
                    "b...........F",
                    "m...........F",
                    "h....###....#",
                    "l...........c",
                    "t...........c",
                    "u#c#P#KK#T###",
                }
            },
        };

        static readonly Dictionary<char, string> StationByChar = new Dictionary<char, string>
        {
            { '#', "CounterTop" }, { 'q', "CounterTop_isSpawn_HoldPoint" }, { 'c', "ChoppingBoard" }, { 'S', "StoveStation" }, { 'F', "StoveStation" }, { 'K', "SinkStation" },
            { 'P', "PlateStation" }, { 'D', "DeliveryCounter_scale" }, { 'T', "TrashCan" },
            { 'l', "IngredientCrate_Lettuce" }, { 't', "IngredientCrate_Tomato" }, { 'r', "IngredientCrate_Carrot" }, { 'u', "IngredientCrate_Cucumber" },
            { 'b', "IngredientCrate_Bun" }, { 'm', "IngredientCrate_Meat" }, { 'h', "IngredientCrate_Cheese" },
        };

        static bool OverwriteLayouts;

        [MenuItem("PanicKitchen/World 1/Build Levels (giữ layout đã có)")]
        public static void Build()
        {
            OverwriteLayouts = false;
            BuildAll();
        }

        [MenuItem("PanicKitchen/World 1/Build Levels (ghi đè layout)")]
        public static void BuildOverwrite()
        {
            if (!EditorUtility.DisplayDialog("Ghi đè layout", "Sinh lại toàn bộ Layout_*.prefab từ lưới ký tự — mọi chỉnh sửa tay trong prefab layout sẽ mất. Tiếp tục?", "Ghi đè", "Huỷ")) return;
            OverwriteLayouts = true;
            BuildAll();
        }

        static void BuildAll()
        {
            var world = EnsureWorld();
            if (world == null)
            {
                Debug.LogError("[World1LevelBuilder] Không có WorldSO (World_Burger/World_Farmhouse).");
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
                if (level.thumbnail == null && thumbnail != null) level.thumbnail = thumbnail;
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

        // World cũ (World_Burger) được đổi tên/ID tại chỗ → giữ GUID, scene/level không vỡ.
        static WorldSO EnsureWorld()
        {
            const string oldPath = WorldDir + "World_Farmhouse.asset";
            const string newPath = WorldDir + "World_Burger.asset";
            if (AssetDatabase.LoadAssetAtPath<WorldSO>(newPath) == null && AssetDatabase.LoadAssetAtPath<WorldSO>(oldPath) != null)
                AssetDatabase.RenameAsset(oldPath, "World_Burger");
            var world = AssetDatabase.LoadAssetAtPath<WorldSO>(newPath);
            if (world == null) { world = ScriptableObject.CreateInstance<WorldSO>(); AssetDatabase.CreateAsset(world, newPath); }
            world.ID = "world_burger";
            world.worldName = "Burger Bistro";
            world.platedVisualSet = AssetDatabase.LoadAssetAtPath<PlatedVisualSetSO>(WorldDir + "PlatedVisualSet_Burger.asset");
            EditorUtility.SetDirty(world);
            return world;
        }

        static GameObject EnsureEnvironment()
        {
            string envPath = WorldDir + "Env_World_Farmhouse.prefab";
            if (!OverwriteLayouts && File.Exists(envPath)) return AssetDatabase.LoadAssetAtPath<GameObject>(envPath);
            return KayKitEnvironmentBuilder.Build(envPath);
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
            // Layout đã có (có thể đã được chỉnh tay trong prefab) → giữ nguyên, trừ khi chạy "Build Levels (ghi đè layout)".
            if (!OverwriteLayouts && File.Exists(path)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var pot = AssetDatabase.LoadAssetAtPath<GameObject>(PotPath);
            var pan = AssetDatabase.LoadAssetAtPath<GameObject>(PanPath);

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
                    go.transform.position = new Vector3((colF - (cols - 1) * 0.5f) * Cell, 0f, WallRowZ - r * Cell); // gốc Station nằm ở sàn (visual KayKit cao 0.6 tính từ gốc)
                    go.transform.rotation = Quaternion.Euler(0f, FacingYaw(ch, r, c, rows, cols), 0f);

                    var anchor = go.AddComponent<LevelAnchor>();
                    var so = new SerializedObject(anchor);
                    so.FindProperty("_stationPrefab").objectReferenceValue = prefab;
                    if (ch == 'S') so.FindProperty("_initialItemPrefab").objectReferenceValue = pot;
                    else if (ch == 'F') so.FindProperty("_initialItemPrefab").objectReferenceValue = pan;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        // Quầy xếp hình chữ U (cột trái, cột phải, hàng dưới), tường + DeliveryCounter ở hàng 0: mặt sau của station quay ra phía ngoài.
        // Thùng nguyên liệu không xoay để icon trên nắp luôn đứng thẳng với camera.
        static float FacingYaw(char ch, int r, int c, int rows, int cols)
        {
            if ("ltrubmh".IndexOf(ch) >= 0) return 0f;
            if (r == rows - 1) return 180f;
            if (c == 0) return -90f;
            if (c == cols - 1) return 90f;
            return 0f;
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
