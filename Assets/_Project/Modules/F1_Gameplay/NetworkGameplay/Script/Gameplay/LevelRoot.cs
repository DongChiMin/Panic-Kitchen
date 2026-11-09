// Thuộc Assembly: PanicKitchen.Network.Gameplay
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Root của level prefab theo cấu trúc 2 nhánh:
    ///   Environment — sàn, tường, trang trí (thuần visual, mọi máy tự instantiate cục bộ).
    ///   Layout      — các LevelAnchor (server dùng để spawn station; client bỏ nhánh này).
    /// Level prefab không có component này = layout kiểu cũ (anchor nằm trực tiếp dưới root,
    /// môi trường lấy từ WorldSO.environmentPrefab).
    /// </summary>
    [DisallowMultipleComponent]
    public class LevelRoot : MonoBehaviour
    {
        public const string EnvironmentName = "Environment";
        public const string LayoutName = "Layout";

        [SerializeField] private Transform _environment;
        [SerializeField] private Transform _layout;

        public Transform Environment => _environment != null ? _environment : transform.Find(EnvironmentName);
        public Transform Layout => _layout != null ? _layout : transform.Find(LayoutName);

        /// <summary>Dùng bởi level editor khi tạo/nâng cấp level prefab.</summary>
        public void Configure(Transform environment, Transform layout)
        {
            _environment = environment;
            _layout = layout;
        }
    }
}
