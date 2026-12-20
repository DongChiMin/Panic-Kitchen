// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Linq;
using PanicKitchen.Item;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Dựng Tutorial + các level World 1 (mỗi level một lưới 11×7 riêng, chung khung nhà hàng):
    ///   Layout — anchor station từ lưới (ký hiệu ở World1LevelBuilder), bước lưới = đúng 1 ô station (1.5) để quầy khít nhau.
    ///   Environment — nhà hàng quanh bếp: bếp (sàn caro, tường cutaway phía trước, hàng sau đặt tủ lạnh/lò nướng không tương tác
    ///   ở các ô trống) · phòng ăn sau cửa sổ giao món · hiên ăn ngoài trời bên trái · sân sau bên phải · vỉa hè + đường phía trước.
    ///   LevelSO (món, thời gian, sao, đĩa bẩn) + thumbnail render từ góc camera gameplay + đồng bộ LevelDatabase (panel chọn level ở lobby).
    /// Collider chỉ đặt ở bếp (tường + đồ hàng sau) để người chơi không đi xuyên; phần ngoài bếp thuần visual.
    /// Ràng buộc lưới: 7 hàng × 11 cột; hàng 0 có "DD" ở cột 5-6 (cửa sổ giao món trong tường sau) và cột 4 trống (cửa nhân viên).
    /// Menu: PanicKitchen/KayKit/Build Tutorial Level · PanicKitchen/World 1/Build Levels
    /// </summary>
    public static class KitchenLevelBuilder
    {
        public class LevelDef
        {
            public string asset, layout, thumb, id, name;
            public int order, orders, one, two, three;
            public float duration;
            public bool tutorial, dirty;
            public int stationPlates;
            public string[] dishes, grid;
        }

        const string LevelDir = "Assets/_Project/Modules/F3_ItemData/Data/Level/";
        const string ThumbDir = "Assets/_Project/Modules/F3_ItemData/Data/IconKK/";
        const string LevelDbPath = "Assets/_Menu/Modules/F3_Data/Level/LevelDatabase.asset";
        const string PotPath = "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/Pot/Prefab/Pot.prefab";
        const string PanPath = "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/Pan/Prefab/Pan.prefab";

        // Tutorial chỉ có salad xà lách + salad cà chua: không bếp nấu, không bồn rửa.
        // P = PlateStation: nơi đĩa (sạch, vì PlateBeDirty = false) quay về sau khi giao món.
        public static readonly LevelDef Tutorial = new LevelDef
        {
            asset = LevelDir + "Level_Tutorial.asset", layout = "Layout_Tutorial", thumb = "Thumb_Level_Tutorial", id = "tutorial", name = "Tutorial",
            tutorial = true, stationPlates = 2, order = 1, duration = 120, orders = 1, one = 80, two = 160, three = 240, dishes = new[] { "salad_t", "salad_l", "salad_lt" },
            grid = new[]
            {
                "#....DD...#",
                "t.........#",
                "l.........#",
                "#.........P",
                "#.........#",
                "#.........#",
                "#c#c###T###",
            },
        };

        // Mỗi level một kiểu bếp: chữ L + đảo · đảo thớt giữa · hai bếp nhỏ ngăn bởi vách quầy · nguyên liệu ở tường sau + đảo ·
        // hành lang (vách quầy ngang, hai lối hai đầu) · hai đảo nhỏ. Không có thịt → không chảo; bếp 'S' có sẵn nồi.
        public static readonly LevelDef[] World1 =
        {
            new LevelDef // 1-1 Sashimi (cá hoặc tôm) — quầy chữ L + đảo đặt đồ
            {
                asset = "Assets/Resources/Levels/Level_1.asset", layout = "Layout_W1_1", thumb = "Thumb_Level_1", id = "w1_1", name = "Level 1",
                order = 1, duration = 180, orders = 2, one = 120, two = 240, three = 360, dishes = new[] { "sashimi_fish", "sashimi_prawn" },
                grid = new[]
                {
                    "#....DD....",
                    "f..........",
                    "w......##..",
                    "#......##..",
                    "c..........",
                    "c..........",
                    "#q#q#P#T###",
                },
            },
            new LevelDef // 1-2 Sushi cá — đảo thớt giữa bếp, nồi cơm bên phải
            {
                asset = LevelDir + "Level_W1_2.asset", layout = "Layout_W1_2", thumb = "Thumb_Level_W1_2", id = "w1_2", name = "Level 2",
                order = 2, duration = 180, orders = 2, one = 200, two = 400, three = 600, dishes = new[] { "sushi_fish" },
                grid = new[]
                {
                    "#....DD...#",
                    "i.........S",
                    "n..#c#c#..S",
                    "f.........#",
                    "#.........q",
                    "#.........q",
                    "#P#T#######",
                },
            },
            new LevelDef // 1-3 Sashimi tôm + Sushi dưa chuột — hai bếp nhỏ: sơ chế (trái) | nấu + rửa (phải), một lối giữa
            {
                asset = LevelDir + "Level_W1_3.asset", layout = "Layout_W1_3", thumb = "Thumb_Level_W1_3", id = "w1_3", name = "Level 3",
                dirty = true, order = 3, duration = 210, orders = 3, one = 240, two = 480, three = 720, dishes = new[] { "sashimi_prawn", "sushi_cucumber" },
                grid = new[]
                {
                    "#....DD...#",
                    "w....#....S",
                    "u....#....S",
                    "#.........#",
                    "c....#....q",
                    "c....#....q",
                    "#in#T#KK#P#",
                },
            },
            new LevelDef // 1-4 Sushi cá / dưa chuột — nguyên liệu dọc tường sau, đảo giữa
            {
                asset = LevelDir + "Level_W1_4.asset", layout = "Layout_W1_4", thumb = "Thumb_Level_W1_4", id = "w1_4", name = "Level 4",
                dirty = true, order = 4, duration = 240, orders = 3, one = 300, two = 550, three = 800, dishes = new[] { "sushi_fish", "sushi_cucumber" },
                grid = new[]
                {
                    "#fni.DD...#",
                    "u.........S",
                    "#...###...S",
                    "c.........#",
                    "c.........q",
                    "#.........q",
                    "#T##KK#P###",
                },
            },
            new LevelDef // 1-5 Pasta sốt cà chua — hành lang: vách quầy ngang chia bếp trên (sơ chế, giao) / dưới (nấu, rửa)
            {
                asset = LevelDir + "Level_W1_5.asset", layout = "Layout_W1_5", thumb = "Thumb_Level_W1_5", id = "w1_5", name = "Level 5",
                dirty = true, order = 5, duration = 240, orders = 3, one = 240, two = 480, three = 720, dishes = new[] { "pasta_tomato" },
                grid = new[]
                {
                    "#a...DD...#",
                    "t.........#",
                    "c.........P",
                    ".###q#q###.",
                    "#.........S",
                    "#.........S",
                    "#c##KK#T##S",
                },
            },
            new LevelDef // 1-6 Salad + Sushi — hai đảo nhỏ, nhiều thớt
            {
                asset = LevelDir + "Level_W1_6.asset", layout = "Layout_W1_6", thumb = "Thumb_Level_W1_6", id = "w1_6", name = "Level 6",
                dirty = true, order = 6, duration = 240, orders = 4, one = 300, two = 600, three = 900, dishes = new[] { "salad_l", "salad_lt", "sushi_fish" },
                grid = new[]
                {
                    "#lt..DD..i#",
                    "n.........S",
                    "f..##.##..S",
                    "c.........#",
                    "c..#c.c#..q",
                    "#.........q",
                    "#T#P#KK####",
                },
            },
        };

        static string[] Grid; // lưới của level đang dựng

        const float K = KayKitVisualSwapper.ItemScale;   // 0.6 — cùng scale với station
        const float T = 4f * K;                           // 2.4 — một tấm tường / ô sàn
        const float Cell = KayKitVisualSwapper.StationFootprint; // 1.5 — ô station, đặt khít không khe
        const float F = 0.85f;                            // scale bàn ghế: ghế cao ~1.0, bàn ~0.85 so với nhân vật ~1.3
        const float FloorY = 0.02f;
        const float RowZ0 = World1LevelBuilder.WallRowZ;  // 5.15 — hàng 0 (DeliveryCounter)
        const float BackZ = RowZ0 + KayKitStationRework.WindowBackZ; // tường sau bếp = mặt cửa sổ của DeliveryCounter
        const float WallX0 = 0.5f * Cell;                 // lưới tường căn theo tâm DeliveryCounter (cột 5.5)
        const float SideX = 5.5f * Cell + 0.15f;          // tường hai bên bếp, sát lưng cột station ngoài cùng
        const float FrontZ = RowZ0 - 6.5f * Cell - 0.15f; // tường thấp phía trước, sát lưng hàng station cuối
        const float DinL = WallX0 - 8.5f * T, DinR = WallX0 + 7.5f * T, DinBack = BackZ + 4f * T;

        static Transform _floor, _walls, _kitchen, _dining, _outside, _blockers;
        static Material _grass, _pave, _patio, _yard, _wood, _leaf, _trunk, _pole, _lamp, _hedge, _road, _bin;

        [MenuItem("PanicKitchen/KayKit/Build Tutorial Level")]
        public static void BuildTutorial() => BuildLevels(new[] { Tutorial });

        [MenuItem("PanicKitchen/World 1/Build Levels")]
        public static void BuildWorld1() => BuildLevels(World1);

        static void BuildLevels(LevelDef[] defs)
        {
            KayKitVisualSwapper.EnsureMaterials();
            CreateMaterials();
            var report = new System.Text.StringBuilder("[KitchenLevelBuilder]\n");
            foreach (LevelDef def in defs)
            {
                string error = ValidateGrid(def.grid);
                if (error != null) { Debug.LogError("[KitchenLevelBuilder] " + def.id + ": " + error); continue; }
                Grid = def.grid;
                GameObject layout = BuildLayoutPrefab(LevelDir + "Prefab/" + def.layout + ".prefab");
                if (layout == null) continue;
                LevelSO level = BuildLevelSO(def, layout);
                level.thumbnail = RenderThumbnail(def, layout);
                EditorUtility.SetDirty(level);
                report.AppendLine("  " + def.id + " → " + def.layout + " (" + string.Join(", ", def.dishes) + ")");
            }
            SyncLevelDatabase();
            AssetDatabase.SaveAssets();
            Debug.Log(report.ToString());
        }

        static string ValidateGrid(string[] g)
        {
            if (g.Length != 7) return "lưới phải 7 hàng";
            foreach (string row in g) if (row.Length != 11) return "mỗi hàng phải 11 ký tự: '" + row + "'";
            if (g[0][5] != 'D' || g[0][6] != 'D') return "hàng 0 cột 5-6 phải là DD (cửa sổ giao món)";
            if (g[0][4] != '.') return "hàng 0 cột 4 phải trống (cửa nhân viên)";
            return null;
        }

        // Prefab layout: LevelRoot + Environment + Layout. Prefab chưa có thì copy khuôn tutorial; prefab cũ (anchor nằm thẳng dưới root)
        // được nâng cấp tại chỗ — giữ GUID nên LevelSO đang trỏ tới không vỡ.
        static GameObject BuildLayoutPrefab(string path)
        {
            if (!System.IO.File.Exists(path)) AssetDatabase.CopyAsset(LevelDir + "Prefab/Layout_Tutorial.prefab", path);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.name = System.IO.Path.GetFileNameWithoutExtension(path);
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = root.transform.GetChild(i);
                    if (child.name != LevelRoot.EnvironmentName && child.name != LevelRoot.LayoutName) Object.DestroyImmediate(child.gameObject);
                }
                Transform env = root.transform.Find(LevelRoot.EnvironmentName) ?? Group(root.transform, LevelRoot.EnvironmentName);
                Transform layout = root.transform.Find(LevelRoot.LayoutName) ?? Group(root.transform, LevelRoot.LayoutName);
                var levelRoot = root.GetComponent<LevelRoot>();
                if (levelRoot == null) levelRoot = root.AddComponent<LevelRoot>();
                levelRoot.Configure(env, layout);

                if (!BuildLayout(layout)) return null;
                for (int i = env.childCount - 1; i >= 0; i--) Object.DestroyImmediate(env.GetChild(i).gameObject);
                _floor = Group(env, "Floor"); _walls = Group(env, "Walls"); _kitchen = Group(env, "KitchenDecor");
                _dining = Group(env, "Dining"); _outside = Group(env, "Outside"); _blockers = Group(env, "Blockers");

                BuildGround();
                BuildWalls();
                BuildKitchen();
                BuildDining();
                BuildPatio();
                BuildYard();
                BuildStreet();

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // ───────────────────────── Station (Layout) ─────────────────────────
        static bool BuildLayout(Transform layout)
        {
            var lookup = World1LevelBuilder.BuildStationLookup();
            var pot = AssetDatabase.LoadAssetAtPath<GameObject>(PotPath);
            var pan = AssetDatabase.LoadAssetAtPath<GameObject>(PanPath);
            int rows = Grid.Length, cols = Grid[0].Length;
            for (int i = layout.childCount - 1; i >= 0; i--) Object.DestroyImmediate(layout.GetChild(i).gameObject);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    char ch = Grid[r][c];
                    if (ch == '.') continue;
                    float colF = c;
                    if (ch == 'D' || ch == 'K') { if (c > 0 && Grid[r][c - 1] == ch) continue; colF = c + 0.5f; } // station 2 ô đặt ở trung điểm
                    string name;
                    NetworkObject prefab;
                    if (!World1LevelBuilder.StationByChar.TryGetValue(ch, out name) || !lookup.TryGetValue(name, out prefab))
                    {
                        Debug.LogError("[KitchenLevelBuilder] Ký tự '" + ch + "' chưa có station trong NetworkPrefabs.");
                        return false;
                    }
                    var go = new GameObject(name + "_" + r + "_" + c);
                    go.transform.SetParent(layout, false);
                    go.transform.position = new Vector3((colF - (cols - 1) * 0.5f) * Cell, 0f, RowZ0 - r * Cell);
                    go.transform.rotation = Quaternion.Euler(0f, World1LevelBuilder.FacingYaw(ch, r, c, rows, cols), 0f);
                    var so = new SerializedObject(go.AddComponent<LevelAnchor>());
                    so.FindProperty("_stationPrefab").objectReferenceValue = prefab;
                    if (ch == 'S') so.FindProperty("_initialItemPrefab").objectReferenceValue = pot;
                    else if (ch == 'F') so.FindProperty("_initialItemPrefab").objectReferenceValue = pan;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            return true;
        }

        // ───────────────────────── LevelSO + thumbnail + LevelDatabase ─────────────────────────
        static LevelSO BuildLevelSO(LevelDef def, GameObject layout)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelSO>(def.asset);
            if (level == null) { level = ScriptableObject.CreateInstance<LevelSO>(); AssetDatabase.CreateAsset(level, def.asset); }
            level.ID = def.id;
            level.levelName = def.name;
            level.levelDuration = def.duration;
            level.PlateBeDirty = def.dirty;
            level.plateStationStock = def.stationPlates;
            level.isDebug = false;
            level.isTutorial = def.tutorial;
            level.world = AssetDatabase.LoadAssetAtPath<WorldSO>("Assets/_Project/Modules/F3_ItemData/Data/World/World_Burger.asset");
            level.levelPrefab = layout;
            level.oneStarScore = def.one;
            level.twoStarScore = def.two;
            level.threeStarScore = def.three;
            level.unlockOrder = def.order;
            level.MaxConcurrentOrders = def.orders;
            level.availableRecipes = new System.Collections.Generic.List<DishSO>();
            foreach (string id in def.dishes)
            {
                var dish = AssetDatabase.LoadAssetAtPath<DishSO>("Assets/_Project/Modules/F3_ItemData/Data/Dish/Dish_" + id + ".asset");
                if (dish == null) Debug.LogError("[KitchenLevelBuilder] Thiếu Dish_" + id + " — chạy 'Build Menu Content' trước.");
                else level.availableRecipes.Add(dish);
            }
            return level;
        }

        // Thumbnail cho panel chọn level: layout + station chụp từ góc camera gameplay.
        static Sprite RenderThumbnail(LevelDef def, GameObject layout)
        {
            string path = ThumbDir + def.thumb + ".png";
            Snapshot.Render(path, 640, 360, false, new Vector3(0f, 15.5f, -9.2f), new Vector3(58f, 0f, 0f), 45f, root =>
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(layout, root);
                inst.transform.localPosition = Vector3.zero;
                foreach (LevelAnchor anchor in inst.GetComponentsInChildren<LevelAnchor>(true))
                {
                    if (anchor.StationPrefab == null) continue;
                    var st = (GameObject)PrefabUtility.InstantiatePrefab(anchor.StationPrefab.gameObject, root);
                    st.transform.SetPositionAndRotation(anchor.SpawnPosition, anchor.SpawnRotation);
                }
            });
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // Panel chọn level ở lobby đọc LevelDatabase (khu _Menu, không tham chiếu được kiểu → sửa qua SerializedObject):
        // Tutorial + World 1 theo đúng thứ tự ở đầu chapter 0; giữ các level khác (như MechanicTest) phía sau.
        static void SyncLevelDatabase()
        {
            var ordered = new System.Collections.Generic.List<Object>();
            foreach (LevelDef def in new[] { Tutorial }.Concat(World1))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelSO>(def.asset);
                if (level != null) ordered.Add(level);
            }

            var db = AssetDatabase.LoadMainAssetAtPath(LevelDbPath);
            if (db == null) { Debug.LogError("[KitchenLevelBuilder] Không thấy " + LevelDbPath); return; }
            var so = new SerializedObject(db);
            var levels = so.FindProperty("chapters").GetArrayElementAtIndex(0).FindPropertyRelative("levels");
            var rest = new System.Collections.Generic.List<Object>();
            for (int i = 0; i < levels.arraySize; i++)
            {
                Object o = levels.GetArrayElementAtIndex(i).objectReferenceValue;
                if (o != null && !ordered.Contains(o)) rest.Add(o);
            }
            levels.arraySize = ordered.Count + rest.Count;
            for (int i = 0; i < ordered.Count; i++) levels.GetArrayElementAtIndex(i).objectReferenceValue = ordered[i];
            for (int i = 0; i < rest.Count; i++) levels.GetArrayElementAtIndex(ordered.Count + i).objectReferenceValue = rest[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            var world = AssetDatabase.LoadAssetAtPath<WorldSO>("Assets/_Project/Modules/F3_ItemData/Data/World/World_Burger.asset");
            if (world != null)
            {
                world.levels = ordered.ConvertAll(o => (LevelSO)o);
                EditorUtility.SetDirty(world);
            }
        }

        // Tâm X của cột c trên lưới station.
        static float ColX(int c) { return (c - (Grid[0].Length - 1) * 0.5f) * Cell; }

        // ───────────────────────── Sàn ─────────────────────────
        static void BuildGround()
        {
            // Sàn bếp caro; tấm rìa lấn ra ngoài tường sẽ bị sàn hiên/sân/vỉa hè (cao hơn 0.01) che.
            for (int k = -4; k <= 3; k++)
                for (float z = BackZ - T * 0.5f; z > FrontZ - T; z -= T)
                    Place(_floor, "floor_kitchen", WallX0 + k * T, z, 0, Vector3.one * K, FloorY - 0.5f * K);

            Slab(_floor, "Grass", new Vector3(-0.5f, 0, 5f), new Vector3(90f, 0.02f, 60f), 0.01f, _grass);
            Slab(_floor, "DiningFloor", Mid(DinL, DinR, BackZ, DinBack), Size(DinL, DinR, BackZ, DinBack), 0.03f, _wood);
            Slab(_floor, "Patio", Mid(DinL, -SideX - 0.15f, FrontZ - 0.15f, BackZ), Size(DinL, -SideX - 0.15f, FrontZ - 0.15f, BackZ), 0.03f, _patio);
            Slab(_floor, "Yard", Mid(SideX + 0.15f, DinR, FrontZ - 0.15f, BackZ), Size(SideX + 0.15f, DinR, FrontZ - 0.15f, BackZ), 0.03f, _yard);
            Slab(_floor, "Sidewalk", Mid(-45f, 45f, -9.5f, FrontZ - 0.15f), Size(-45f, 45f, -9.5f, FrontZ - 0.15f), 0.035f, _pave);
            Slab(_floor, "Curb", Mid(-45f, 45f, -9.8f, -9.5f), Size(-45f, 45f, -9.8f, -9.5f), 0.12f, _pole);
            Slab(_floor, "Road", Mid(-45f, 45f, -17f, -9.8f), Size(-45f, 45f, -17f, -9.8f), 0.02f, _road);
            for (float x = -42f; x < 45f; x += 4f)
                Slab(_floor, "RoadLine", new Vector3(x, 0, -13.4f), new Vector3(2f, 0, 0.25f), 0.025f, _lamp);
        }

        // ───────────────────────── Tường ─────────────────────────
        static void BuildWalls()
        {
            // Một dải tường liền z = BackZ chạy hết bề ngang nhà hàng: đoạn giữa là tường sau bếp, hai bên là mặt tiền phòng ăn.
            for (int k = -8; k <= 7; k++)
            {
                if (k == 0) continue; // ô cửa sổ order của DeliveryCounter
                string w;
                switch (k)
                {
                    case -7: case -5: case 4: case 6: w = "wall_window_open"; break;
                    case -6: case 5: w = "wall_doorway"; break;      // cửa vào phòng ăn từ hiên / cửa sân sau
                    case -1: w = "wall_doorway"; break;              // cửa nhân viên bếp ↔ phòng ăn
                    default: w = "wall"; break;
                }
                float x = WallX0 + k * T;
                Place(_walls, w, x, BackZ, 0, Vector3.one * K, 0);
                if (w == "wall_doorway") Place(_walls, k == -6 ? "door_B" : "door_A", x, BackZ, 0, Vector3.one * K, FloorY);
            }
            Block(new Vector3(0, 1.2f, BackZ), new Vector3(2 * SideX, 2.4f, 0.3f));

            // Tường hai bên bếp: có cửa sổ nhìn ra hiên/sân; tấm cuối cắt ngắn để dừng đúng tường trước.
            foreach (float sx in new[] { -SideX, SideX })
            {
                float yaw = sx < 0 ? 90 : 270;
                int i = 0;
                for (float z = BackZ - T * 0.5f; z + T * 0.5f > FrontZ + 0.01f; z -= T, i++)
                {
                    float lo = Mathf.Max(z - T * 0.5f, FrontZ), len = z + T * 0.5f - lo;
                    string w = (i == 1 || i == 3) && len >= T ? "wall_window_open" : "wall";
                    Place(_walls, w, sx, (lo + z + T * 0.5f) * 0.5f, yaw, new Vector3(K * len / T, K, K), 0);
                }
                Block(new Vector3(sx, 1.2f, (BackZ + FrontZ) * 0.5f), new Vector3(0.3f, 2.4f, BackZ - FrontZ));
            }

            // Tường trước kiểu cutaway (thấp) để camera vẫn thấy hàng station.
            for (int k = -4; k <= 3; k++)
            {
                float lo = Mathf.Max(WallX0 + (k - 0.5f) * T, -SideX), hi = Mathf.Min(WallX0 + (k + 0.5f) * T, SideX);
                Place(_walls, "wall", (lo + hi) * 0.5f, FrontZ, 0, new Vector3(K * (hi - lo) / T, 0.12f, K), 0);
            }
            Block(new Vector3(0, 1.2f, FrontZ), new Vector3(2 * SideX, 2.4f, 0.3f));

            // Phòng ăn: tường hông + tường sau.
            for (int i = 0; i < 4; i++)
            {
                float z = BackZ + (i + 0.5f) * T;
                Place(_walls, i % 2 == 0 ? "wall_window_open" : "wall", DinL, z, 90, Vector3.one * K, 0);
                Place(_walls, i % 2 == 0 ? "wall_window_open" : "wall", DinR, z, 270, Vector3.one * K, 0);
            }
            for (int k = -8; k <= 7; k++)
                Place(_walls, k % 3 == 0 ? "wall_window_closed" : "wall", WallX0 + k * T, DinBack, 180, Vector3.one * K, 0);

            // Cột ở mọi góc nhà.
            foreach (var p in new[] { new Vector2(-SideX, BackZ), new Vector2(SideX, BackZ), new Vector2(-SideX, FrontZ), new Vector2(SideX, FrontZ),
                                       new Vector2(DinL, BackZ), new Vector2(DinR, BackZ), new Vector2(DinL, DinBack), new Vector2(DinR, DinBack) })
                Place(_walls, "pillar_B", p.x, p.y, 0, Vector3.one * K, 0);
        }

        // ───────────────────────── Bếp ─────────────────────────
        static void BuildKitchen()
        {
            float z = RowZ0;                               // hàng sau của lưới station
            Vector3 s = new Vector3(Cell / 2f, K, Cell / 2f); // fbx rộng 2 → vừa ô 1.5 như station, giữ cao K

            // Ô trống ở hàng sau chỉ đặt thiết bị cao (tủ lạnh, lò nướng) — không dùng quầy có đồ bày trên mặt để người chơi
            // không nhầm là chỗ đặt đồ. Cột 4 để trống (lối ra cửa nhân viên), cột 5-6 là cửa sổ giao món.
            string[] byCol = { "fridge_A", "fridge_A", "fridge_B", "oven", null, null, null, "oven", "fridge_B", "fridge_A", "fridge_A" };
            for (int c = 0; c < byCol.Length; c++)
                if (byCol[c] != null && Grid[0][c] == '.') Appliance(byCol[c], ColX(c), z, s);

        }

        // Đồ đứng ở hàng sau: kéo vừa ô station + collider chặn người chơi.
        static void Appliance(string fbx, float x, float z, Vector3 scale)
        {
            if (Place(_kitchen, fbx, x, z, 0, scale, FloorY) == null) return;
            Block(new Vector3(x, 1.2f, z), new Vector3(Cell - 0.05f, 2.4f, Cell - 0.05f));
        }

        // ───────────────────────── Phòng ăn ─────────────────────────
        static void BuildDining()
        {
            // Lối đi giữa (sau cửa sổ giao món) để trống; hàng trước bàn 4 ghế, hàng sau bàn 2 ghế.
            foreach (float x in new[] { -16.6f, -11.6f, -6.6f, 7.9f, 12.9f }) Table(_dining, "table_round_A_decorated", "chair_A", x, 9.9f, 1.75f, 4);
            foreach (float x in new[] { -14.1f, -9.1f, -4.6f, 6.4f, 11.4f, 16.2f }) Table(_dining, "table_round_A", "chair_A", x, 13.7f, 1.75f, 2);
            // (Không đặt cột giữa phòng ăn: từ camera gameplay đỉnh cột nhô lên sau tường bếp trông như mảng tường lệch.)
            // Quầy nhận món phía phòng ăn, ngay sau cửa sổ.
            Place(_dining, "kitchentable_A_large", WallX0, BackZ + 1.0f, 0, Vector3.one * K, FloorY);
            Place(_dining, "menu", WallX0 - 0.5f, BackZ + 1.0f, 180, Vector3.one * K, FloorY + K);
            Place(_dining, "menu", WallX0 + 0.5f, BackZ + 1.0f, 180, Vector3.one * K, FloorY + K);
        }

        // ───────────────────────── Hiên trái (ăn ngoài trời) ─────────────────────────
        static void BuildPatio()
        {
            Table(_outside, "table_round_A_small_decorated", "chair_B", -12.4f, 2.6f, 1.15f, 2);
            Table(_outside, "table_round_A_small_decorated", "chair_B", -16.8f, 2.6f, 1.15f, 2);
            Table(_outside, "table_round_A_small", "chair_B", -12.4f, -1.4f, 1.15f, 4);
            Table(_outside, "table_round_A_small_decorated", "chair_B", -16.8f, -1.4f, 1.15f, 2);
            // Bảng menu cạnh cửa vào phòng ăn.
            Place(_outside, "menu", WallX0 - 6 * T + 1.4f, BackZ - 0.6f, 0, Vector3.one * K * 1.4f, 0.03f);
            // Hàng rào cây bao hiên, chừa lối vào từ vỉa hè.
            Hedge(DinL + 0.3f, DinL + 0.3f, FrontZ, BackZ - 0.4f);
            Hedge(DinL + 0.3f, -15.6f, FrontZ, FrontZ);
            Hedge(-12.6f, -SideX - 0.6f, FrontZ, FrontZ);
        }

        // ───────────────────────── Sân sau phải (kho hàng) ─────────────────────────
        static void BuildYard()
        {
            float x = SideX + 1.3f;
            string[] crates = { "crate_tomatoes", "crate_potatoes", "crate_onions", "crate_carrots", "crate_lettuce", "crate_cheese" };
            for (int i = 0; i < crates.Length; i++)
                Place(_outside, crates[i], x + (i % 2) * 1.3f, 4.6f - (i / 2) * 1.3f, (i * 17) % 30 - 15, Vector3.one * K, 0.03f);
            Place(_outside, "crate", x, 4.6f, 5, Vector3.one * K, 0.03f + 0.8f * K);           // chồng thùng
            Place(_outside, "crate", 15.8f, 4.9f, 0, Vector3.one * K, 0.03f);
            Place(_outside, "crate", 15.8f, 4.9f, 12, Vector3.one * K, 0.03f + 0.8f * K);
            Place(_outside, "crate_buns", 17.2f, 4.9f, -10, Vector3.one * K, 0.03f);
            Place(_outside, "crate_steak", 17.2f, 3.6f, 6, Vector3.one * K, 0.03f);
            Place(_outside, "dishrack_plates", 13.4f, 5.5f, 0, Vector3.one * K, 0.03f);
            Place(_outside, "chair_stool", 13.6f, 1.4f, 0, Vector3.one * F, 0.03f);
            Place(_outside, "chair_stool", 14.8f, 0.8f, 0, Vector3.one * F, 0.03f);
            // Thùng rác lớn sát hàng rào.
            var bin = Group(_outside, "Dumpster");
            Prim(bin, PrimitiveType.Cube, "Body", new Vector3(17.2f, 0.6f, -2.2f), new Vector3(1.2f, 1.1f, 2.2f), _bin, true);
            Prim(bin, PrimitiveType.Cube, "Lid", new Vector3(17.15f, 1.2f, -2.2f), new Vector3(1.3f, 0.12f, 2.3f), _pole, true);
            Hedge(DinR - 0.3f, DinR - 0.3f, FrontZ, BackZ - 0.4f);
            Hedge(SideX + 0.6f, 11.6f, FrontZ, FrontZ);
            Hedge(14.6f, DinR - 0.3f, FrontZ, FrontZ);
        }

        // ───────────────────────── Vỉa hè + cảnh quan ─────────────────────────
        static void BuildStreet()
        {
            foreach (float x in new[] { -24f, -17.6f, 11.6f, 18f, 24f }) Lamp(x, -8.9f);
            foreach (var p in new[] { new Vector2(-22.5f, 0f), new Vector2(-23.5f, 6.5f), new Vector2(-22f, 12f), new Vector2(21.5f, -1f),
                                       new Vector2(22.5f, 5.5f), new Vector2(21.5f, 12.5f), new Vector2(-26f, -6f), new Vector2(25.5f, -6.5f) })
                Tree(p.x, p.y);
            // Ghế chờ trước cửa hàng.
            Place(_outside, "chair_B", -14.8f, -6.4f, 180, Vector3.one * F, 0.035f);
            Place(_outside, "chair_B", -13.6f, -6.4f, 180, Vector3.one * F, 0.035f);
        }

        // ───────────────────────── Helpers ─────────────────────────
        static void Table(Transform parent, string table, string chair, float x, float z, float r, int chairs)
        {
            Place(parent, table, x, z, 0, Vector3.one * F, FloorY + 0.01f);
            for (int i = 0; i < chairs; i++)
            {
                float a = (chairs == 2 ? 90f + i * 180f : i * 90f);
                Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Place(parent, chair, x + d.x * r, z + d.z * r, a + 180f, Vector3.one * F, FloorY + 0.01f); // ghế quay mặt vào bàn
            }
        }

        static void Hedge(float x0, float x1, float z0, float z1)
        {
            Vector3 c = new Vector3((x0 + x1) * 0.5f, 0.33f, (z0 + z1) * 0.5f);
            Vector3 s = new Vector3(Mathf.Abs(x1 - x0) + 0.6f, 0.6f, Mathf.Abs(z1 - z0) + 0.6f);
            Prim(_outside, PrimitiveType.Cube, "Hedge", c, s, _hedge, true);
        }

        static void Tree(float x, float z)
        {
            var t = Group(_outside, "Tree");
            Prim(t, PrimitiveType.Cylinder, "Trunk", new Vector3(x, 0.8f, z), new Vector3(0.35f, 0.8f, 0.35f), _trunk, true);
            Prim(t, PrimitiveType.Sphere, "Leaves", new Vector3(x, 2.3f, z), new Vector3(2.2f, 1.9f, 2.2f), _leaf, true);
            Prim(t, PrimitiveType.Sphere, "Leaves", new Vector3(x + 0.3f, 3.2f, z - 0.2f), new Vector3(1.5f, 1.3f, 1.5f), _leaf, true);
        }

        static void Lamp(float x, float z)
        {
            var t = Group(_outside, "StreetLamp");
            Prim(t, PrimitiveType.Cylinder, "Pole", new Vector3(x, 1.3f, z), new Vector3(0.14f, 1.3f, 0.14f), _pole, true);
            Prim(t, PrimitiveType.Sphere, "Light", new Vector3(x, 2.75f, z), Vector3.one * 0.45f, _lamp, false);
        }

        // Đặt fbx KayKit: tâm XZ bounds tại (x,z), đáy mesh tại bottomY (bottomY = 0 với tường/cột).
        static GameObject Place(Transform parent, string fbxName, float x, float z, float yaw, Vector3 scale, float bottomY)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitVisualSwapper.FbxDir + fbxName + ".fbx");
            if (fbx == null) { Debug.LogError("Thiếu fbx KayKit: " + fbxName); return null; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, parent);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            KayKitVisualSwapper.ApplyMaterial(inst);
            inst.transform.localScale = scale;
            inst.transform.rotation = Quaternion.Euler(0, yaw, 0);
            inst.transform.position = Vector3.zero;
            Bounds b = KayKitVisualSwapper.RendererBounds(inst.transform) ?? new Bounds();
            inst.transform.position = new Vector3(x - b.center.x, bottomY - b.min.y, z - b.center.z);
            return inst;
        }

        static void Block(Vector3 center, Vector3 size)
        {
            var go = new GameObject("Blocker");
            go.transform.SetParent(_blockers, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
        }

        static void Slab(Transform parent, string name, Vector3 mid, Vector3 size, float topY, Material mat)
        {
            var go = Prim(parent, PrimitiveType.Cube, name, new Vector3(mid.x, topY - 0.1f, mid.z), new Vector3(size.x, 0.2f, size.z), mat, false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static GameObject Prim(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, bool shadows)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        static Transform Group(Transform parent, string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            return g;
        }

        static Vector3 Mid(float x0, float x1, float z0, float z1) { return new Vector3((x0 + x1) * 0.5f, 0, (z0 + z1) * 0.5f); }
        static Vector3 Size(float x0, float x1, float z0, float z1) { return new Vector3(x1 - x0, 0, z1 - z0); }

        static void CreateMaterials()
        {
            _grass = KayKitStationRework.MarkerMaterial("Mat_Env_Grass", new Color(0.49f, 0.74f, 0.36f));
            _hedge = KayKitStationRework.MarkerMaterial("Mat_Env_Hedge", new Color(0.30f, 0.58f, 0.27f));
            _leaf = KayKitStationRework.MarkerMaterial("Mat_Env_Leaf", new Color(0.36f, 0.66f, 0.30f));
            _trunk = KayKitStationRework.MarkerMaterial("Mat_Env_Trunk", new Color(0.50f, 0.34f, 0.22f));
            _pave = KayKitStationRework.MarkerMaterial("Mat_Env_Sidewalk", new Color(0.80f, 0.78f, 0.74f));
            _patio = KayKitStationRework.MarkerMaterial("Mat_Env_Patio", new Color(0.86f, 0.66f, 0.50f));
            _yard = KayKitStationRework.MarkerMaterial("Mat_Env_Yard", new Color(0.64f, 0.64f, 0.62f));
            _wood = KayKitStationRework.MarkerMaterial("Mat_Env_WoodFloor", new Color(0.70f, 0.49f, 0.32f));
            _pole = KayKitStationRework.MarkerMaterial("Mat_Env_Pole", new Color(0.30f, 0.32f, 0.36f));
            _road = KayKitStationRework.MarkerMaterial("Mat_Env_Road", new Color(0.27f, 0.28f, 0.31f));
            _bin = KayKitStationRework.MarkerMaterial("Mat_Env_Dumpster", new Color(0.22f, 0.45f, 0.36f));
            _lamp = KayKitStationRework.MarkerMaterial("Mat_Env_Lamp", new Color(1f, 0.92f, 0.65f));
            _lamp.EnableKeyword("_EMISSION");
            _lamp.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.5f) * 1.5f);
            AssetDatabase.SaveAssets();
        }
    }
}
