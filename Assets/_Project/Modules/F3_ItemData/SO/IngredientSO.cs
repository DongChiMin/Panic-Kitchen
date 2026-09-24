using UnityEngine;

namespace PanicKitchen.Item
{
    public enum PreparationState
    {
        Raw,        // Sống / Nguyên bản
        Chopped,    // Đã thái / Chặt
        Cooked,     // Đã nấu chín
        Burnt       // Đã cháy
    }

    [CreateAssetMenu(fileName = "New_Ingredient", menuName = "PanicKitchen/Items/Ingredient")]
    public class IngredientSO : ScriptableObject
    {
        [Header("Basic Info")]
        public string IngredientId;
        public string ingredientName;
        public Color Color;
        public Sprite Icon;

        [Header("Visual Prefabs")]
        public GameObject rawPrefab;      // Mesh củ cà chua nguyên quả
        public GameObject choppedPrefab;  // Mesh cà chua đã thái lát
        public GameObject cookedPrefab;   // Mesh cà chua đã chín/xào
        public GameObject burntPrefab;    // Mesh cục tro đen

        [Header("Capabilities (Khả năng chế biến)")]
        public bool canBeChopped = true;  // Rong biển -> false
        public bool canBeCooked = false;  // Rong biển -> false

        [Header("Settings")]
        public float defaultChopTime = 3f;  // Thời gian cần thái (giây)
        public float defaultCookTime = 5f;  // Thời gian cần nấu (giây)

        /// <summary>
        /// Hàm tiện ích lấy Prefab 3D theo trạng thái chế biến
        /// </summary>
        public GameObject GetPrefabForState(PreparationState state)
        {
            GameObject result = state switch
            {
                PreparationState.Chopped => choppedPrefab,
                PreparationState.Cooked  => cookedPrefab,
                PreparationState.Burnt   => burntPrefab,
                _                        => rawPrefab
            };

            // Tự động kiểm tra: Nếu Mesh ở trạng thái đó bị NULL, trả về Mesh gốc rawPrefab
            return result != null ? result : rawPrefab;
        }
    }
}
