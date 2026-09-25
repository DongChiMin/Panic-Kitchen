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
        public string DishName;
        public Sprite DishIcon;
        public int BaseScore = 100;
        public float CookTime = 10f;
        public List<IngredientRequirement> requiredIngredients;
        public Dish DishPrefab;

        public bool IsDishMatch(IngredientSO ingredient, PreparationState state)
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
        /// Kiểm tra xem danh sách nguyên liệu và trạng thái chuẩn bị có khớp với công thức món ăn hay không 
        /// và nguyên liệu cần thiết có đúng RequiredState hay không 
        /// </summary>
        /// <param name="ingredients"></param>
        /// <param name="requiredState"></param>
        /// <returns></returns>
        public bool IsDishMatch(List<IngredientRequirement> ingredients)
        {
            // Nếu trong nồi chưa có gì, tùy vào game bạn muốn trả về true (đang trống) hay false
            if (ingredients == null || ingredients.Count == 0)
            {
                Debug.LogWarning($"IsDishMatch: Ingredients list is null or empty for dish {DishName}. Returning false.");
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
    }
}
