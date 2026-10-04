using System.Collections.Generic;
using PanicKitchen.Item;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class PotDishDetector : MonoBehaviour
    {
        public bool IsAllIngredientsCooked => _isCooked;
        public DishSO MatchingRecipe => _matchingRecipe;
        public List<DishSO> Recipes => _availableRecipes;
        public DishSO MaxCookedCountRecipe => _maxCookedCountRecipe;

        [Header("Debug")]
        [SerializeField] private List<DishSO> _availableRecipes;
        [SerializeField] private DishSO _maxCookedCountRecipe;   // Recipe có số lượng nguyên liệu cooked nhiều nhất
        [SerializeField] private DishSO _matchingRecipe;
        [SerializeField] private bool _isCooked;

        private List<IngredientRequirement> _cookedIngredientsTemp;

        void Awake()
        {
            _cookedIngredientsTemp = new List<IngredientRequirement>();
            _availableRecipes = new List<DishSO>();
            _maxCookedCountRecipe = null;
            _matchingRecipe = null;
            _isCooked = false;
        }

        public void Init(LevelSO levelData)
        {
            _availableRecipes.Clear();
            foreach (var recipe in levelData.availableRecipes)
            {
                //Chỉ add các công thức có món ăn cooked
                if (IsContainCookedIngredient(recipe.requiredIngredients))
                {
                    _availableRecipes.Add(recipe);
                }
            }
            _availableRecipes.Sort((a, b) => b.GetCookedIngredientCount().CompareTo(a.GetCookedIngredientCount())); // Sắp xếp theo số lượng nguyên liệu cooked giảm dần

            //Tìm công thức có số lượng nguyên liệu cooked nhiều nhất
            _maxCookedCountRecipe = GetMaxCookedCountRecipe(_availableRecipes);
        }

        public void UpdateIngredientList(List<IngredientRequirement> ingredients)
        {
            RefreshMatchingRecipe(ingredients);
            
            _isCooked = CheckingCompleted(ingredients);
        }

        private bool IsContainCookedIngredient(List<IngredientRequirement> ingredients)
        {
            foreach (var ingredient in ingredients)
            {
                if (ingredient.requiredState == PreparationState.Cooked)
                {
                    return true;
                }
            }
            return false;
        }

        private DishSO GetMaxCookedCountRecipe(List<DishSO> recipes)
        {
            DishSO maxCookedCountRecipe = null;
            int maxCookedCount = 0;

            foreach (var recipe in recipes)
            {
                int cookedCount = 0;
                foreach (var ingredient in recipe.requiredIngredients)
                {
                    if (ingredient.requiredState == PreparationState.Cooked)
                    {
                        cookedCount++;
                    }
                }

                if (cookedCount > maxCookedCount)
                {
                    maxCookedCount = cookedCount;
                    maxCookedCountRecipe = recipe;
                }
            }

            return maxCookedCountRecipe;
        }

        private void RefreshMatchingRecipe(List<IngredientRequirement> ingredients)
        {
            if(ingredients == null || ingredients.Count == 0)
            {
                _matchingRecipe = null;
                return;
            }

            //Chuyển preparationState thành cooked để kiểm tra công thức
            _cookedIngredientsTemp.Clear();
            _cookedIngredientsTemp.AddRange(ingredients);
            for(int i = 0; i < _cookedIngredientsTemp.Count; i++)
            {
                var ingredient = _cookedIngredientsTemp[i];
                ingredient.requiredState = PreparationState.Cooked;
            }

            //Tìm công thức khớp với danh sách nguyên liệu đã nấu chín
            foreach (var recipe in _availableRecipes)
            {
                if (recipe.IsContainAllCooked(_cookedIngredientsTemp))
                {
                    _matchingRecipe = recipe;
                    return;
                }
            }
            _matchingRecipe = null; // Không tìm thấy công thức khớp
        }

        //Kiểm tra nguyên liệu đã được nấu đầy đủ chưa
        private bool CheckingCompleted(List<IngredientRequirement> ingredients)
        {
            if(_matchingRecipe == null) return false;

            return _matchingRecipe.IsContainAllCooked(ingredients);
        }
    }
}