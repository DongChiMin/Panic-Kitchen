using Unity.Netcode;
using UnityEngine;
using System;
using PanicKitchen.Core;
using System.Collections.Generic;
using PanicKitchen.Item;

namespace PanicKitchen.Network.Gameplay
{
    public class PlateManagerNetworkAdapter : NetworkBehaviour
    {
        [SerializeField] private PlateManager plateManager;
        [SerializeField] private int poolingSize;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            // if (IsServer)
            // {
            //     List<DishSO> dishes = plateManager.LevelSO.availableRecipes;
            //     foreach(DishSO dish in dishes)
            //     {
            //         Dish dishPrefab = dish.DishPrefab;
            //         if(dishPrefab == null)
            //         {
            //             Debug.LogError($"DishPrefab is not assigned for {dish.name}. Please assign a DishPrefab in the DishSO.");
            //             continue;
            //         }

            //         NetworkItemSpawner.Instance.RegisterPrefab(dishPrefab.gameObject, poolingSize);
            //     }
            // }
        }
    }
}