using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Item;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Holdable
{
    public class IngredientCarrierUI : MonoBehaviour
    {
        [SerializeField] private List<Image> _placeholderUI;
        [SerializeField] private Sprite _defaultPlaceholderSprite;
        [SerializeField] private int _defaultPlaceholderCount = 1;
        [SerializeField] private bool _onlyCookedIngredients = false;
        [Tooltip("Icon hiển thị thay cho nguyên liệu đã cháy (để trống = giữ icon nguyên liệu).")]
        [SerializeField] private Sprite _burntSprite;
        
        public void Init(LevelSO levelData)
        {
            //Ẩn tất cả các placeholder UI ban đầu
            TogglePlaceholderByQuantity(_defaultPlaceholderCount);
        }

        public void ToggleUI(bool isActive)
        {
            gameObject.SetActive(isActive);
        }

        /// <summary>
        /// ShowingRecipe = maxCookedCountRecipe nếu không có công thức nào khớp 
        /// </summary>
        /// <param name="showingRecipe"></param>
        /// <param name="ingredients"></param>
        public void UpdateIngredientUI(DishSO showingRecipe, List<IngredientRequirement> ingredients)
        {
            //Nếu không có nguyên liệu nào, hiển thị placeholder mặc định
            if (ingredients == null || ingredients.Count == 0)
            {
                TogglePlaceholderByQuantity(_defaultPlaceholderCount);
                return;
            }

            //Nếu có công thức khớp -> Cập nhật số lượng placeholder
            if (showingRecipe != null)
            {
                int requiredCount = 0;
                if (!_onlyCookedIngredients)
                {
                    requiredCount = showingRecipe.requiredIngredients.Count;
                }
                else
                {
                    requiredCount = showingRecipe.GetCookedIngredientCount();
                }
                TogglePlaceholderByQuantity(requiredCount);
            }

            //Nếu có nguyên liệu -> Cập nhật sprite vào placeholder
            if (ingredients.Count > 0)
            {
                for (int i = 0; i < _placeholderUI.Count; i++)
                {
                    if (i < ingredients.Count)
                    {
                        bool isBurnt = ingredients[i].requiredState == PreparationState.Burnt && _burntSprite != null;
                        _placeholderUI[i].sprite = isBurnt ? _burntSprite : ingredients[i].ingredient.Icon;
                    }
                }
            }
        }

        public void TogglePlaceholderByQuantity(int quantity)
        {
            for(int i = 0; i < _placeholderUI.Count; i++)
            {
                _placeholderUI[i].sprite = _defaultPlaceholderSprite;
                if(i < quantity)
                {
                    _placeholderUI[i].gameObject.SetActive(true);
                }
                else
                {
                    _placeholderUI[i].gameObject.SetActive(false);
                }
            }
        }
    }
}
