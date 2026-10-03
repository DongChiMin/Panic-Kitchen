using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Item;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Holdable
{
    public class IngredientCarrierUI : MonoBehaviour
    {
        public int CurrentPlaceholderCount => _placeholderUI.FindAll(p => p.gameObject.activeSelf).Count;
        [SerializeField] private List<Image> _placeholderUI;
        [SerializeField] private Sprite _defaultPlaceholderSprite;
        [SerializeField] private int _defaultPlaceholderCount = 1;

        [Header("DEBUG")]
        [SerializeField] private List<DishSO> _availableRecipes;
        
        public void Init(LevelSO levelData)
        {
            _availableRecipes = levelData.availableRecipes;
            _availableRecipes.Sort((a, b) => b.requiredIngredients.Count.CompareTo(a.requiredIngredients.Count));

            //Ẩn tất cả các placeholder UI ban đầu
            TogglePlaceholderByQuantity(_defaultPlaceholderCount);
        }

        public void ToggleUI(bool isActive)
        {
            gameObject.SetActive(isActive);
        }

        public void UpdateIngredientUI(List<IngredientRequirement> ingredients)
        {
            //Nếu không có nguyên liệu nào, hiển thị placeholder mặc định
            if(ingredients == null || ingredients.Count == 0)
            {
                TogglePlaceholderByQuantity(_defaultPlaceholderCount);
                return;
            }

            //1. Xác định công thức đầu tiên khớp với danh sách nguyên liệu hiện tại
            DishSO matchingRecipe = null;
            foreach (var recipe in _availableRecipes)
            {
                if (recipe.IsContainAny(ingredients))
                {
                    matchingRecipe = recipe;
                    break;
                }
            }

            //2. Hiện thị placeholder theo số luọng
            // Nếu tìm thấy công thức khớp, cập nhật UI dựa trên số lượng nguyên liệu yêu cầu
            if(matchingRecipe != null)
            {
                int requiredCount = matchingRecipe.requiredIngredients.Count;

                TogglePlaceholderByQuantity(requiredCount);
            }
            //Nếu không, hiển thị số placeholder dựa theo món yêu cầu nhiều nguyên liệu nhất
            else
            {
                int maxIngredients = 0;
                foreach (var recipe in _availableRecipes)
                {
                    if (recipe.requiredIngredients.Count > maxIngredients)
                    {
                        maxIngredients = recipe.requiredIngredients.Count;
                    }
                }
                TogglePlaceholderByQuantity(maxIngredients);
            }

            //3. Điền các nguyên liệu đang có vào placeholder UI
            for(int i = 0; i < _placeholderUI.Count; i++)
            {
                if(i < ingredients.Count)
                {
                    _placeholderUI[i].sprite = ingredients[i].ingredient.Icon;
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

        private int GetCookedIngredientCount(List<IngredientRequirement> ingredients)
        {
            int count = 0;
            foreach(var ingredient in ingredients)
            {
                if(ingredient.requiredState == PreparationState.Cooked)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
