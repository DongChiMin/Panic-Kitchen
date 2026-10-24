
using System.Collections.Generic;
using PanicKitchen.Item;
using PanicKitchen.LocalObjectSpawner;
using UnityEngine;

namespace PanicKitchen.Gameplay
{
    public class DishManager : MonoBehaviour
    {
        [SerializeField] private LevelSO _levelData;

        void Start()
        {
            _levelData = GameplayLevelSelection.Resolve(_levelData);
            List<DishSO> dishes = _levelData.availableRecipes;
            foreach (DishSO dish in dishes)
            {
                Dish dishPrefab = dish.DishPrefab;
                if (dishPrefab == null)
                {
                    Debug.LogError($"DishPrefab is not assigned for {dish.name}. Please assign a DishPrefab in the DishSO.");
                    continue;
                }

                LocalItemSpawner.Instance.RegisterPrefab(dishPrefab.gameObject, 5);
            }
        }
    }
}
