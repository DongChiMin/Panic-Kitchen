using Unity.Netcode;
using UnityEngine;
using System;
using PanicKitchen.Core;
using System.Collections.Generic;
using PanicKitchen.Item;

namespace PanicKitchen.Network.Gameplay
{
    public class PotManager : Singleton<PotManager>
    {
        public LevelSO LevelSO => _levelData;
        
        [Header("Placeholder")]
        [SerializeField] private LevelSO _levelData;
        [SerializeField] private List<PotNetworkAdapter> _pots = new List<PotNetworkAdapter>();

        public void RegisterPot(PotNetworkAdapter pot)
        {
            _levelData = GameplayLevelSelection.Resolve(_levelData);
            _pots.Add(pot);
            pot.Init(_levelData);
        }
    }
}
