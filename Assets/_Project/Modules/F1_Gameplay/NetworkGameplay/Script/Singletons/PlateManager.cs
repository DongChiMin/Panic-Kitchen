using Unity.Netcode;
using UnityEngine;
using System;
using PanicKitchen.Core;
using System.Collections.Generic;
using PanicKitchen.Item;

namespace PanicKitchen.Network.Gameplay
{
    public class PlateManager : Singleton<PlateManager>
    {
        public LevelSO LevelSO => _levelData;
        
        [Header("Placeholder")]
        [SerializeField] private LevelSO _levelData;
        [SerializeField] private List<PlateNetworkAdapter> _plates = new List<PlateNetworkAdapter>();

        public void RegisterPlate(PlateNetworkAdapter plate)
        {
            _levelData = GameplayLevelSelection.Resolve(_levelData);
            _plates.Add(plate);
            plate.Init(_levelData);
        }
    }
}
