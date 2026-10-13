using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Item
{

    [CreateAssetMenu(fileName = "New_Dish_Database", menuName = "PanicKitchen/DishDatabase")]
    public class DishDatabaseSO : ScriptableObject
    {
        public List<DishSO> _dishes;

        public DishSO GetDishById(string dishId)
        {
            foreach (var dish in _dishes)
            {
                if (dish.DishID == dishId)
                {
                    return dish;
                }
            }
            Debug.LogWarning($"Dish with ID {dishId} not found in the database.");
            return null;
        }
    }
}
