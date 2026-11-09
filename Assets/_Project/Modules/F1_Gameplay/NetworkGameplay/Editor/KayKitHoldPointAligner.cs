// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Căn lại HoldPoint của station theo bề mặt thật của mesh KayKit (đo từ mesh bounds, không theo số cố định) để đồ đặt lên
    /// không bị chìm vào mesh. Chỉ đổi Y của HoldPoint, giữ X/Z. Chạy lại bao nhiêu lần cũng được (idempotent).
    /// Menu: PanicKitchen/KayKit/Align Hold Points
    /// </summary>
    public static class KayKitHoldPointAligner
    {
        const string Stations = "Assets/_Project/Modules/F2_RuntimeEntities/Stations/";

        class Rule
        {
            public string prefab;       // prefab station (gốc, variant tự kế thừa)
            public string holdPath;     // đường dẫn tới HoldPoint từ root
            public string part;         // tên part trong __KayKitVisual dùng làm bề mặt
            public bool useBottom;      // true: lấy đáy part (đồ nằm trong khung), false: lấy đỉnh
            public float lift;          // nâng thêm (m) so với mốc
        }

        static readonly Rule[] Rules =
        {
            new Rule { prefab = "CounterTop/Prefab/CounterTop.prefab", holdPath = "HoldPoint", part = "kitchencounter_straight_A" },
            new Rule { prefab = "StoveStation/Prefab/StoveStation.prefab", holdPath = "HoldPoint", part = "stove_single_countertop" },
            new Rule { prefab = "ChoppingBoard/Prefab/ChoppingBoard.prefab", holdPath = "HoldPoint", part = "cuttingboard" },
            // Đĩa dựng đứng trong khe giá (HoldPoint xoay X 90° trên prefab, gốc đĩa = tâm mặt đáy):
            // đáy giá + chiều dày thanh 0.05 + bán kính đĩa 0.475.
            new Rule { prefab = "PlateStation/Prefab/PlateStation.prefab", holdPath = "HoldPoint", part = "dishrack", useBottom = true, lift = 0.525f },
            new Rule { prefab = "SinkStation/Prefab/SinkStation.prefab", holdPath = "PlateCarrier/HoldPoint", part = "kitchentable_A" },
        };

        [MenuItem("PanicKitchen/KayKit/Align Hold Points")]
        public static void AlignAll()
        {
            var report = new StringBuilder("[KayKitHoldPointAligner]\n");
            foreach (Rule r in Rules)
            {
                string path = Stations + r.prefab;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Transform holder = root.transform.Find(KayKitVisualSwapper.NewVisual);
                    Transform part = holder != null ? holder.Find(r.part) : null;
                    Transform hold = root.transform.Find(r.holdPath);
                    if (part == null || hold == null)
                    {
                        report.AppendLine($"  ! {r.prefab}: thiếu part '{r.part}' hoặc HoldPoint '{r.holdPath}'");
                        continue;
                    }

                    float edge = SurfaceY(root.transform, part, r.useBottom) + r.lift;
                    Vector3 local = root.transform.InverseTransformPoint(hold.position);
                    float before = local.y;
                    local.y = edge;
                    hold.position = root.transform.TransformPoint(local);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    report.AppendLine($"  {root.name}: {r.holdPath} y {before:F2} → {edge:F2}  ({(r.useBottom ? "đáy" : "đỉnh")} {r.part})");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log(report.ToString());
        }

        // Đỉnh (hoặc đáy) của part trong toạ độ local của root, tính từ mesh bounds × ma trận (luôn mới, không phụ thuộc Renderer.bounds).
        static float SurfaceY(Transform root, Transform part, bool bottom)
        {
            float top = float.MinValue, low = float.MaxValue;
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            foreach (MeshFilter mf in part.GetComponentsInChildren<MeshFilter>(false))
            {
                if (mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                Matrix4x4 m = toRoot * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = b.center + new Vector3((i & 1) == 0 ? -b.extents.x : b.extents.x, (i & 2) == 0 ? -b.extents.y : b.extents.y, (i & 4) == 0 ? -b.extents.z : b.extents.z);
                    float y = m.MultiplyPoint3x4(c).y;
                    top = Mathf.Max(top, y);
                    low = Mathf.Min(low, y);
                }
            }
            return bottom ? low : top;
        }
    }
}
