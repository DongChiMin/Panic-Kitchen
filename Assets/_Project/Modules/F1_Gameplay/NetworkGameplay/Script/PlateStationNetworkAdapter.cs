

using System;
using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.NetworkGameplay
{
    public class PlateStationNetworkAdapter : NetworkBehaviour, ICarrier
    {
        [SerializeField] private PlateNetworkAdapter _platePrefab;
        [SerializeField] private LevelSO _levelSO;
        [SerializeField] private float _respawnTime = 5f;
        [SerializeField] private Transform _holdPoint;
        [SerializeField] private float _offsetPlatePos = 0.3f;

        private bool _plateBeDirty = false;
        private ulong _networkId;
        private Stack<IHoldable> _carryingItem = new Stack<IHoldable>();

        void Awake()
        {
            _plateBeDirty = _levelSO.PlateBeDirty;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _networkId = NetworkObjectId;

            DeliveryCounterNetworkAdapter.Instance.OnPlateDelivered += HandlePlateDelivered;
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            DeliveryCounterNetworkAdapter.Instance.OnPlateDelivered -= HandlePlateDelivered;
        }

        private void HandlePlateDelivered(PlateNetworkAdapter plate)
        {
            if(!IsServer) return;

            StartCoroutine(RespawnPlateAfterDelay(plate, _respawnTime));
        }

        IEnumerator RespawnPlateAfterDelay(PlateNetworkAdapter plate, float delay)
        {
            yield return new WaitForSeconds(delay);

            //TODO: Dirty Plate logic
            // if (_plateBeDirty)
            // {
            //     plate.SetDirty();
            // }

            GameObject obj = NetworkItemSpawner.Instance.Server_SpawnItem(_platePrefab.gameObject, transform.position, transform.rotation);
            IHoldable holdable = obj.GetComponent<IHoldable>();
            if (holdable != null)
            {
                Server_CarryItem(holdable);
                holdable.Server_OnPickedUp(this);
            }
            else
            {
                Debug.LogWarning($"PlateStationNetworkAdapter: The spawned object does not have an IHoldable component.");
            } 
        }

        #region ICarrier Implementation

        public ulong NetworkId => _networkId; //ID của client đang cầm vật phẩm
        public bool IsCarrying => _carryingItem.Count > 0;  //Kiểm tra xem Carrier có đang cầm vật phẩm hay không
        public IHoldable CarryingItem => _carryingItem.Count > 0 ? _carryingItem.Peek() : null; //Lấy vật phẩm đang được cầm bởi Carrier
        public bool CanGiveItem => _carryingItem.Count > 0; //Kiểm tra xem Carrier có thể đưa vật phẩm hay không
        public IHoldable ItemToGive => _carryingItem.Count > 0 ? _carryingItem.Peek() : null; //Lấy vật phẩm từ Carrier
        public bool IsBeingDisable => false;
        public Transform Transform => transform; //Lấy transform của Carrier
        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }

        public bool CanCarry(IHoldable holdable)
        {
            return false;   //Không cho phép cầm vật phẩm từ bên ngoài
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            _carryingItem.Push(holdable);

            int stackCount = _carryingItem.Count;
            float offset = _offsetPlatePos * (stackCount - 1);

            holdable.GetTransform().SetParent(transform);
            holdable.GetTransform().localPosition = Vector3.zero + _holdPoint.localPosition + offset * Vector3.up;
            holdable.GetTransform().localRotation = Quaternion.identity;
        }

        public void Server_DropItem()
        {
            if (_carryingItem.Count > 0)
            {
                _carryingItem.Pop();
            }
            else
            {
                Debug.LogWarning($"PlateStationNetworkAdapter: No item to drop.");
            }
        }
        #endregion

    }
}