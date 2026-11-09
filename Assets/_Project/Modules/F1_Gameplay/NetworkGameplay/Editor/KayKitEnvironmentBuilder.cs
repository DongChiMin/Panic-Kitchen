// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Dựng môi trường tĩnh (sàn + tường + trang trí) cho World 1 từ KayKit. Thuần visual, không NetworkObject, không collider
    /// (LevelLoader instantiate local ở mọi máy). Dùng cho WorldSO.environmentPrefab của layout kiểu cũ (không LevelRoot).
    /// Menu: PanicKitchen/KayKit/Build Environment
    /// </summary>
    public static class KayKitEnvironmentBuilder
    {
        const float K = KayKitVisualSwapper.ItemScale;
        const float Tile = 4f * K;          // floor_kitchen / wall rộng 4 đơn vị KayKit
        // Tường sau nằm ngay sau hàng 0 của mọi layout (ô DeliveryCounter) — cùng mặt phẳng với cửa sổ order của DeliveryCounter.
        const float BackZ = World1LevelBuilder.WallRowZ + KayKitStationRework.WindowBackZ;
        // Tường sau lát theo lưới Tile căn vào tâm DeliveryCounter (x = nửa ô) để cửa sổ của nó khớp đúng một tấm (k = 0).
        const float WallOriginX = World1LevelBuilder.Cell * 0.5f;
        const int WallFirst = -5, WallLast = 4;
        const float SideX = 12.2f;
        const float FrontZ = -9.6f;
        const float FloorTopY = 0.02f;

        [MenuItem("PanicKitchen/KayKit/Build Environment")]
        public static void BuildMenu()
        {
            Build("Assets/_Project/Modules/F3_ItemData/Data/World/Env_World_Farmhouse.prefab");
        }

        public static GameObject Build(string path)
        {
            KayKitVisualSwapper.EnsureMaterials();
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            var root = new GameObject("Env_World_Farmhouse");
            var floor = Group(root, "Floor");
            var walls = Group(root, "Walls");
            var decor = Group(root, "Decor");

            // Sàn: lát kín vùng chơi (tâm tile ở lưới Tile, top của tile = FloorTopY).
            int nx = Mathf.CeilToInt(SideX / Tile);
            for (int ix = -nx; ix <= nx; ix++)
                for (float z = FrontZ; z <= BackZ + Tile; z += Tile)
                    Place(floor, "floor_kitchen", new Vector3(ix * Tile, 0, z), 0, FloorTopY - 0.5f * K);   // floor_kitchen cao 0.5 đơn vị

            // Tường sau (mặt trong hướng về -z), xen cửa sổ; tấm k = 0 là cửa sổ order của DeliveryCounter nên bỏ trống.
            float left = WallOriginX + (WallFirst - 0.5f) * Tile, right = WallOriginX + (WallLast + 0.5f) * Tile;
            for (int k = WallFirst; k <= WallLast; k++)
            {
                if (k == 0) continue;
                string wall = (k - WallFirst) % 3 == 1 ? "wall_window_closed" : "wall";
                Place(walls, wall, new Vector3(WallOriginX + k * Tile, 0, BackZ), 0, 0);
            }
            // Tường hai bên (quay vào trong)
            for (float z = FrontZ + Tile * 0.5f; z <= BackZ - Tile * 0.5f; z += Tile)
            {
                Place(walls, "wall", new Vector3(left, 0, z), 90, 0);
                Place(walls, "wall", new Vector3(right, 0, z), -90, 0);
            }
            Place(walls, "pillar_A", new Vector3(left, 0, BackZ), 0, 0);
            Place(walls, "pillar_A", new Vector3(right, 0, BackZ), 0, 0);

            // Trang trí sát tường sau, ngoài vùng quầy: tủ lạnh, hood, giá.
            Place(decor, "fridge_A", new Vector3(left + 1.8f, 0, BackZ - 0.9f), 0, 0);
            Place(decor, "fridge_B", new Vector3(right - 1.8f, 0, BackZ - 0.9f), 0, 0);
            Place(decor, "towelrail", new Vector3(-4.5f, 1.0f, BackZ - 0.4f), 0, 0);
            Place(decor, "shelf_papertowel", new Vector3(4.5f, 1.2f, BackZ - 0.4f), 0, 0);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Debug.Log("[KayKitEnvironmentBuilder] Đã dựng " + path);
            return saved;
        }

        static Transform Group(GameObject root, string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(root.transform, false);
            return g.transform;
        }

        // Đặt fbx với scale K, đáy mesh tại y = baseY, tâm XZ của bounds tại (pos.x, pos.z).
        static void Place(Transform parent, string fbxName, Vector3 pos, float yaw, float baseY)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitVisualSwapper.FbxDir + fbxName + ".fbx");
            if (fbx == null) { Debug.LogError("Thiếu fbx KayKit: " + fbxName); return; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, parent);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            KayKitVisualSwapper.ApplyMaterial(inst);
            inst.transform.localScale = Vector3.one * K;
            inst.transform.rotation = Quaternion.Euler(0, yaw, 0);
            inst.transform.position = Vector3.zero;
            Bounds b = KayKitVisualSwapper.RendererBounds(inst.transform) ?? new Bounds();
            inst.transform.position = new Vector3(pos.x - b.center.x, pos.y > 0 ? pos.y - b.min.y : baseY - b.min.y, pos.z - b.center.z);
        }
    }
}
