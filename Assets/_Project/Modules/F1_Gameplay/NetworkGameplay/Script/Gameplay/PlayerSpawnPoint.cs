// Thuộc Assembly: PanicKitchen.Network.Gameplay
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Vị trí xuất hiện của nhân vật thứ <see cref="Index"/> (0..3) khi bắt đầu level, đặt trong nhánh Layout của level prefab.
    /// Mỗi level có sẵn 4 điểm; có bao nhiêu nhân vật thì dùng bấy nhiêu điểm đầu tiên (nhân vật chính của từng người chơi
    /// theo thứ tự lobby, rồi tới nhân vật phụ khi chơi thiếu người). Hướng mũi tên xanh = hướng nhìn lúc xuất hiện.
    /// Level không có điểm nào thì người chơi xếp hàng quanh tâm map như cũ.
    /// </summary>
    public class PlayerSpawnPoint : MonoBehaviour
    {
        public const string GroupName = "PlayerSpawns";
        public const int MaxPoints = 4;

        [SerializeField, Range(0, MaxPoints - 1)] private int _index;

        public int Index => _index;

        public void SetIndex(int index) => _index = Mathf.Clamp(index, 0, MaxPoints - 1);

        /// <summary>Thêm 4 điểm mặc định (lưới 2×2 quanh tâm) vào layout nếu chưa có. Trả về true nếu đã thêm.</summary>
        public static bool EnsureDefaults(Transform layout)
        {
            if (layout == null || layout.GetComponentsInChildren<PlayerSpawnPoint>(true).Length > 0) return false;

            var group = new GameObject(GroupName).transform;
            group.SetParent(layout, false);
            Vector3[] defaults =
            {
                new Vector3(-0.75f, 0f, 0.75f),
                new Vector3(0.75f, 0f, 0.75f),
                new Vector3(-0.75f, 0f, -0.75f),
                new Vector3(0.75f, 0f, -0.75f)
            };
            for (int i = 0; i < MaxPoints; i++)
            {
                var point = new GameObject($"Spawn_{i}").AddComponent<PlayerSpawnPoint>();
                point.transform.SetParent(group, false);
                point.transform.localPosition = defaults[i];
                point.SetIndex(i);
            }
            return true;
        }

#if UNITY_EDITOR
        private static readonly Color[] GizmoColors =
        {
            new Color(1f, 0.35f, 0.3f), new Color(0.3f, 0.6f, 1f), new Color(0.35f, 0.85f, 0.4f), new Color(1f, 0.8f, 0.25f)
        };

        private void OnDrawGizmos()
        {
            Color color = GizmoColors[Mathf.Clamp(_index, 0, MaxPoints - 1)];
            Vector3 p = transform.position;
            UnityEditor.Handles.color = color;
            UnityEditor.Handles.DrawWireDisc(p + Vector3.up * 0.03f, Vector3.up, 0.42f, 3f);
            Gizmos.color = color;
            Gizmos.DrawLine(p + Vector3.up * 0.05f, p + Vector3.up * 0.05f + transform.forward * 0.6f);
            UnityEditor.Handles.Label(p + Vector3.up * 1.2f, $"P{_index + 1}");
        }
#endif
    }
}
