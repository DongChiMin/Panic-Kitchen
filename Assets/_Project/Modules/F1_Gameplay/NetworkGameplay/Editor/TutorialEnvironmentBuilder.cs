// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Dựng lại toàn bộ Layout_Tutorial (giữ LevelRoot):
    ///   Layout — anchor station từ <see cref="Grid"/> (ký hiệu như World1LevelBuilder), bước lưới = đúng 1 ô station (1.5) để quầy khít nhau.
    ///   Environment — nhà hàng quanh bếp: bếp (sàn caro, tường cutaway phía trước, hàng sau đặt tủ lạnh/lò nướng/quầy trang trí
    ///   không tương tác) · phòng ăn sau cửa sổ giao món · hiên ăn ngoài trời bên trái · sân sau bên phải · vỉa hè + đường phía trước.
    /// Collider chỉ đặt ở bếp (tường + đồ hàng sau) để người chơi không đi xuyên; phần ngoài bếp thuần visual.
    /// Menu: PanicKitchen/KayKit/Build Tutorial Level
    /// </summary>
    public static class TutorialEnvironmentBuilder
    {
        // Tutorial chỉ có salad xà lách + salad cà chua: không thịt/bánh, không bếp nấu, không bồn rửa.
        // P = PlateStation: nơi đĩa (sạch, vì Level_Tutorial.PlateBeDirty = false) quay về sau khi giao món.
        public static readonly string[] Grid =
        {
            "#....DD...#",
            "t.........q",
            "l.........q",
            "#.........P",
            "#.........#",
            "#.........#",
            "#c#c###T###",
        };

        const string LayoutPath = "Assets/_Project/Modules/F3_ItemData/Data/Level/Prefab/Layout_Tutorial.prefab";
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
        public static void Build()
        {
            KayKitVisualSwapper.EnsureMaterials();
            CreateMaterials();

            var root = PrefabUtility.LoadPrefabContents(LayoutPath);
            try
            {
                var levelRoot = root.GetComponent<LevelRoot>();
                Transform env = levelRoot != null ? levelRoot.Environment : null;
                Transform layout = levelRoot != null ? levelRoot.Layout : null;
                if (env == null || layout == null) { Debug.LogError("[TutorialEnvironmentBuilder] Layout_Tutorial thiếu LevelRoot/Environment/Layout"); return; }
                if (!BuildLayout(layout)) return;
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

                PrefabUtility.SaveAsPrefabAsset(root, LayoutPath);
                Debug.Log("[TutorialEnvironmentBuilder] Đã dựng lại Environment của " + LayoutPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ───────────────────────── Station (Layout) ─────────────────────────
        static bool BuildLayout(Transform layout)
        {
            var lookup = World1LevelBuilder.BuildStationLookup();
            int rows = Grid.Length, cols = Grid[0].Length;
            for (int i = layout.childCount - 1; i >= 0; i--) Object.DestroyImmediate(layout.GetChild(i).gameObject);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    char ch = Grid[r][c];
                    if (ch == '.') continue;
                    float colF = c;
                    if (ch == 'D') { if (c > 0 && Grid[r][c - 1] == ch) continue; colF = c + 0.5f; } // station 2 ô đặt ở trung điểm
                    string name;
                    NetworkObject prefab;
                    if (!World1LevelBuilder.StationByChar.TryGetValue(ch, out name) || !lookup.TryGetValue(name, out prefab))
                    {
                        Debug.LogError("[TutorialEnvironmentBuilder] Ký tự '" + ch + "' chưa có station trong NetworkPrefabs.");
                        return false;
                    }
                    var go = new GameObject(name + "_" + r + "_" + c);
                    go.transform.SetParent(layout, false);
                    go.transform.position = new Vector3((colF - (cols - 1) * 0.5f) * Cell, 0f, RowZ0 - r * Cell);
                    go.transform.rotation = Quaternion.Euler(0f, World1LevelBuilder.FacingYaw(ch, r, c, rows, cols), 0f);
                    var so = new SerializedObject(go.AddComponent<LevelAnchor>());
                    so.FindProperty("_stationPrefab").objectReferenceValue = prefab;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            return true;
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

            // Hàng sau chỉ dùng thiết bị cao (tủ lạnh, lò nướng) — không dùng quầy có đồ bày trên mặt để người chơi
            // không nhầm là chỗ đặt đồ. Cột 4 để trống (lối ra cửa nhân viên).
            Appliance("fridge_A", ColX(1), z, s);
            Appliance("fridge_B", ColX(2), z, s);
            Appliance("oven", ColX(3), z, s);
            Appliance("oven", ColX(7), z, s);
            Appliance("fridge_B", ColX(8), z, s);
            Appliance("fridge_A", ColX(9), z, s);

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
