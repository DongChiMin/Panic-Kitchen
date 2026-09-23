

using System;
using PanicKitchen.Core;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.NetworkGameplay
{
    public class PlateSpawnerNetworkAdapter : NetworkBehaviour
    {
        [SerializeField] private bool _isSpawn = false;
        [SerializeField] private PlateNetworkAdapter _platePrefab;
        
        private ICarrier _carrier;

        void Awake()
        {
            if(!_isSpawn)
            {
                Destroy(this);
            }

            _carrier = TryGetComponent<ICarrier>(out var carrier) ? carrier : null;
            if(_carrier == null)
            {
                Debug.LogError($"PlateSpawnerNetworkAdapter: No ICarrier component found on {gameObject.name}");
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (IsServer && _isSpawn)
            {
                CreatePlate(OnComplete: () => SpawnPlate());
            }
        }

        private void CreatePlate(Action OnComplete)
        {
            if (_platePrefab == null)
            {
                Debug.LogError("PlateSpawnerNetworkAdapter: Plate prefab is not assigned.");
                return;
            }

            NetworkItemSpawner.Instance.RegisterPrefab(_platePrefab.gameObject, 1, OnComplete);
        }

        private void SpawnPlate()
        {
            if(!IsServer) return;

            GameObject plateInstance = NetworkItemSpawner.Instance.Server_SpawnItem(_platePrefab.gameObject, transform.position, transform.rotation);
            IHoldable plate = plateInstance.GetComponent<IHoldable>();
            if (_carrier != null && plate != null)
            {
                _carrier.Server_CarryItem(plate);
                plate.Server_OnPickedUp(_carrier);
            }
            else
            {
                Debug.LogError("PlateSpawnerNetworkAdapter: Failed to carry the spawned plate. Either carrier or plate is null.");
            }
        }
    }
}