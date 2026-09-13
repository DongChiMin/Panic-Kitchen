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
        public List<IngredientRequirement> requiredIngredients;
        public GameObject DishPrefab;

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
    }
}
