using System.Collections.Generic;
using PanicKitchen.Holdable;
using PanicKitchen.Item;
using UnityEngine;

namespace PanicKitchen.Holdable
{
    public class PotVisual : MonoBehaviour
    {
        [SerializeField] private IngredientCarrierUI _plateIngredientUI;

        // Object gốc của súp trong asset pack, bật/tắt theo việc nồi có nguyên liệu hay không.
        [SerializeField] private GameObject _liquidRoot;

        // Các renderer của súp (mặt súp, bong bóng) được nhuộm theo màu nguyên liệu.
        [SerializeField] private Renderer[] _liquidRenderers;

        private static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _propBlock;

        public void Init(LevelSO levelData)
        {
            _plateIngredientUI.gameObject.SetActive(true);
            _plateIngredientUI.Init(levelData);
        }

        void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            _liquidRoot.SetActive(false);
        }

        public void UpdateDishVisualLocally(DishSO showingRecipe, List<IngredientRequirement> localList)
        {
            // Nếu không có nguyên liệu nào, xóa visual hiện tại
            if (localList.Count == 0)
            {
                _plateIngredientUI.UpdateIngredientUI(showingRecipe, localList);
                _liquidRoot.SetActive(false);
                return;
            }

            //Hiển thị liquid và set màu dựa theo màu các nguyên liệu
            _liquidRoot.SetActive(true);
            TintLiquid(GetAverageColor(localList));

            // Cập nhật UI hiển thị nguyên liệu trong nồi
            _plateIngredientUI.UpdateIngredientUI(showingRecipe, localList);
        }

        private void TintLiquid(Color color)
        {
            foreach (Renderer renderer in _liquidRenderers)
            {
                if (renderer == null) continue;

                renderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(BaseColorID, color);
                renderer.SetPropertyBlock(_propBlock);
            }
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
