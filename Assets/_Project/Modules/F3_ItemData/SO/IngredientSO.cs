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

    // Dụng cụ nấu: nguyên liệu chỉ nấu được trong đúng loại (thịt -> Pan, cơm/súp -> Pot).
    public enum CookwareType
    {
        Pot,
        Pan
    }

    [CreateAssetMenu(fileName = "New_Ingredient", menuName = "PanicKitchen/Items/Ingredient")]
    public class IngredientSO : ScriptableObject
    {
        [Header("Basic Info")]
        public string IngredientId;
        public string ingredientName;
        public Color Color;
        [Tooltip("Màu khi nấu chín (súp/cơm trong nồi). Để alpha = 0 thì tự tính: giữ màu gốc, ấm nhẹ hơn một chút.")]
        public Color cookedColor = new Color(0f, 0f, 0f, 0f);
        public Sprite Icon;

        [Header("Visual Prefabs")]
        public GameObject rawPrefab;      // Mesh củ cà chua nguyên quả
        public GameObject choppedPrefab;  // Mesh cà chua đã thái lát
        public GameObject cookedPrefab;   // Mesh cà chua đã chín/xào
        public GameObject burntPrefab;    // Mesh cục tro đen

        [Header("Capabilities (Khả năng chế biến)")]
        public bool canBeChopped = true;  // Rong biển -> false
        public bool canBeCooked = false;  // Rong biển -> false
        public CookwareType cookware = CookwareType.Pot;  // Chỉ có ý nghĩa khi canBeCooked

        [Header("Settings")]
        public float defaultChopTime = 3f;  // Thời gian cần thái (giây)
        public float defaultCookTime = 5f;  // Thời gian cần nấu (giây)

        private static readonly Color AutoCookedWarmth = new Color(1f, 0.92f, 0.78f);

        /// <summary>Màu hiển thị khi đã chín (luôn alpha 1).</summary>
        public Color GetCookedColor()
        {
            if (cookedColor.a > 0f)
            {
                Color custom = cookedColor;
                custom.a = 1f;
                return custom;
            }

            Color raw = Color;
            raw.a = 1f;
            return Color.Lerp(raw, raw * AutoCookedWarmth, 0.6f);
        }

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
