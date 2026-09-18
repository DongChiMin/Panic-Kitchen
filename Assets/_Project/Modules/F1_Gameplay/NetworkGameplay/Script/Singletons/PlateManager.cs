using Unity.Netcode;
using UnityEngine;
using System;
using PanicKitchen.Core;
using System.Collections.Generic;
using PanicKitchen.Item;
using PanicKitchen.Gameplay;

namespace PanicKitchen.Network.Gameplay
{
    public class PlateManager : Singleton<PlateManager>
    {
        public LevelSO LevelSO => _levelData;
        
        [Header("Placeholder")]
        [SerializeField] private LevelSO _levelData;
        [SerializeField] private List<PlateNetworkAdapter> _plates = new List<PlateNetworkAdapter>();

        void Start()
        {
            List<DishSO> dishes = _levelData.availableRecipes;
            foreach(DishSO dish in dishes)
            {
                Dish dishPrefab = dish.DishPrefab;
                if(dishPrefab == null)
                {
                    Debug.LogError($"DishPrefab is not assigned for {dish.name}. Please assign a DishPrefab in the DishSO.");
                    continue;
                }

                LocalItemSpawner.Instance.RegisterPrefab(dishPrefab.gameObject, 5);
            }
        }

        public void RegisterPlate(PlateNetworkAdapter plate)
        {
            _plates.Add(plate);
            plate.Init(_levelData);
        }
    }
}