using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Item
{
    [CreateAssetMenu(fileName = "New_Ingredient_Database", menuName = "PanicKitchen/Ingredient Database")]
    public class IngredientDatabaseSO : ScriptableObject
    {
        public List<IngredientSO> Ingredients;

        public IngredientSO GetSOById(string id)
        {
            foreach (IngredientSO ingredient in Ingredients)
            {
                if (ingredient.IngredientId == id)
                {
                    return ingredient;
                }
            }
            Debug.LogWarning($"Ingredient with ID '{id}' not found in the database.");
            return null;
        }
    }
}
