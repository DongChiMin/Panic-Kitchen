using System.Collections.Generic;
using PanicKitchen.Holdable;
using PanicKitchen.Item;
using UnityEngine;

namespace PanicKitchen.Holdable
{
    public class PotVisual : MonoBehaviour
    {
        public int CurrentPlaceholderCount => _plateIngredientUI.CurrentPlaceholderCount;
        [SerializeField] private IngredientCarrierUI _plateIngredientUI;        
        [SerializeField] private Renderer _potLiquid;

        public void Init(LevelSO levelData)
        {
            _plateIngredientUI.gameObject.SetActive(true);
            _plateIngredientUI.Init(levelData);
        }

        void Awake()
        {
            _potLiquid.gameObject.SetActive(false);
        }

        public void UpdateDishVisualLocally(List<IngredientRequirement> localList)
        {
            // Nếu không có nguyên liệu nào, xóa visual hiện tại
            if (localList.Count == 0)
            {
                _plateIngredientUI.UpdateIngredientUI(localList);
                _potLiquid.gameObject.SetActive(false);
                return;
            }

            //Hiển thị liquid và set màu dựa theo màu các nguyên liệu
            _potLiquid.gameObject.SetActive(true);
            _potLiquid.material.color = GetAverageColor(localList);

            // Cập nhật UI hiển thị nguyên liệu trong nồi
            _plateIngredientUI.UpdateIngredientUI(localList);
        }

        private Color GetAverageColor(List<IngredientRequirement> ingredients)
        {
            Color mixedColor = ingredients[0].ingredient.Color;
        
            for (int i = 1; i < ingredients.Count; i++)
            {
                mixedColor = Color.Lerp(mixedColor, ingredients[i].ingredient.Color, 0.5f);
            }

            return mixedColor;
        }
    }
}