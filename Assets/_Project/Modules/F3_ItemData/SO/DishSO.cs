using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Item
{
    [System.Serializable]
    public struct IngredientRequirement
    {
        public IngredientSO ingredient;
        public PreparationState requiredState;
    }

    [CreateAssetMenu(fileName = "New_Dish", menuName = "PanicKitchen/Dish")]
    public class DishSO : ScriptableObject
    {
        public string DishID;
        public string DishName;
        public Sprite DishIcon;
        public int BaseScore = 100;
        public float CookTime = 10f;
        public float OrderTimeLimit = 30f;
        public List<IngredientRequirement> requiredIngredients;
        public Dish DishPrefab;

        public bool IsContain(IngredientSO ingredient, PreparationState state)
        {
            foreach (var requirement in requiredIngredients)
            {
                if (requirement.ingredient == ingredient && requirement.requiredState == state)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// kiểm tra danh sách nguyên liệu (có thể thiếu) khớp mới món này hay không
        /// </summary>
        /// <param name="ingredients"></param>
        /// <param name="requiredState"></param>
        /// <returns></returns>
        public bool IsContainAny(List<IngredientRequirement> ingredients)
        {
            // Nếu trong nồi chưa có gì, tùy vào game bạn muốn trả về true (đang trống) hay false
            if (ingredients == null || ingredients.Count == 0)
            {
                Debug.LogWarning($"IsDishContain: Ingredients list is null or empty for dish {DishName}. Returning false.");
                return true;
            }

            // Nếu số lượng nguyên liệu trong nồi nhiều hơn tổng số lượng yêu cầu của công thức -> Sai
            if (ingredients.Count > requiredIngredients.Count) return false;

            //Không cần đủ, chỉ cần nguyên liệu trong nồi thuộc yêu cầu
            foreach(var ingredient in ingredients)
            {
                bool foundMatch = false;
                foreach(var requirement in requiredIngredients)
                {
                    if(ingredient.ingredient == requirement.ingredient && ingredient.requiredState == requirement.requiredState)
                    {
                        foundMatch = true;
                        break;
                    }
                }
                if(!foundMatch) return false; // Nếu có nguyên liệu trong nồi mà không thuộc yêu cầu -> Sai
            }
            return true;
        }

        /// <summary>
        /// Kiểm tra danh sách nguyên liệu (đầy đủ) khớp với món này hay không
        /// </summary>
        /// <param name="ingredients"></param>
        /// <returns></returns>
        public bool IsContainAll(List<IngredientRequirement> ingredients)
        {
            // Nếu trong nồi chưa có gì, tùy vào game bạn muốn trả về true (đang trống) hay false
            if (ingredients == null || ingredients.Count == 0)
            {
                Debug.LogWarning($"IsDishMatch: Ingredients list is null or empty for dish {DishName}. Returning false.");
                return false;
            }

            // Nếu số lượng nguyên liệu trong nồi khác với tổng số lượng yêu cầu của công thức -> Sai
            if (ingredients.Count != requiredIngredients.Count) return false;

            // Kiểm tra từng nguyên liệu trong nồi có khớp với yêu cầu không
            foreach(var requirement in requiredIngredients)
            {
                bool foundMatch = false;
                foreach(var ingredient in ingredients)
                {
                    if(ingredient.ingredient == requirement.ingredient && ingredient.requiredState == requirement.requiredState)
                    {
                        foundMatch = true;
                        break;
                    }
                }
                if(!foundMatch) return false; // Nếu có nguyên liệu yêu cầu mà không có trong nồi -> Sai
            }
            return true; // Tất cả nguyên liệu đều khớp
        }

        /// <summary>
        /// Kiểm tra danh sách nguyên liệu có danh sách cooked khớp với danh sách cooked của món hay ko
        /// </summary>
        /// <param name="ingredients"></param>
        /// <returns></returns>
        public bool IsContainAllCooked(List<IngredientRequirement> ingredients)
        {
            // Nếu trong nồi chưa có gì, tùy vào game bạn muốn trả về true (đang trống) hay false
            if (ingredients == null || ingredients.Count == 0)
            {
                Debug.LogWarning($"IsDishContainCooked: Ingredients list is null or empty for dish {DishName}. Returning false.");
                return false;
            }

            int checkingCookedCount = 0;
            int requiredCookedCount = 0;

            //Kiểm tra nếu có ngyên liệu ko ở dạng cooked -> false
            foreach(var ingredient in ingredients)
            {
                if(ingredient.requiredState != PreparationState.Cooked) return false; // Chỉ kiểm tra nguyên liệu đã nấu chín
                checkingCookedCount++;
            }

            // Kiểm tra từng nguyên liệu trong nồi có khớp với yêu cầu không
            foreach(var requirement in requiredIngredients)
            {
                if(requirement.requiredState != PreparationState.Cooked) continue; // Chỉ kiểm tra nguyên liệu yêu cầu phải nấu chín

                requiredCookedCount++;
                bool foundMatch = false;
                foreach(var ingredient in ingredients)
                {
                    if(ingredient.ingredient == requirement.ingredient && ingredient.requiredState == PreparationState.Cooked)
                    {
                        foundMatch = true;
                        break;
                    }
                }
                if(!foundMatch) return false; // Nếu có nguyên liệu yêu cầu mà không có trong nồi -> Sai
            }

            if(checkingCookedCount != requiredCookedCount) return false; // Nếu số lượng nguyên liệu nấu chín trong nồi khác với yêu cầu -> Sai
            return true; // Tất cả nguyên liệu đều khớp
        }

        public int GetCookedIngredientCount()
        {
            int cookedCount = 0;
            foreach (var ingredient in requiredIngredients)
            {
                if (ingredient.requiredState == PreparationState.Cooked)
                {
                    cookedCount++;
                }
            }
            return cookedCount;
        }
    }
}
