

using System;
using PanicKitchen.Core;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.NetworkGameplay
{
    public class PlateStationNetworkAdapter : NetworkBehaviour, ICarrier
    {
        [SerializeField] private bool _plateBeDirty = false;
        [SerializeField] private float _respawnTime = 5f;
        private ulong _networkId;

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
            Debug.Log($"PlateStationNetworkAdapter: Plate delivered with ID {_networkId}. Plate is dirty: {_plateBeDirty}");
        }

        #region ICarrier Implementation

        public ulong NetworkId => _networkId; //ID của client đang cầm vật phẩm
        public bool IsCarrying => false;  //Kiểm tra xem Carrier có đang cầm vật phẩm hay không
        public IHoldable CarryingItem => null; //Lấy vật phẩm đang được cầm bởi Carrier
        public bool CanGiveItem => false; //Kiểm tra xem Carrier có thể đưa vật phẩm hay không
        public IHoldable ItemToGive => null; //Lấy vật phẩm từ Carrier
        public bool IsBeingDisable => false;
        public Transform Transform => transform; //Lấy transform của Carrier
        public Transform GetHoldPoint()
        {
            return null;
        }

        public bool CanCarry(IHoldable holdable)
        {
            return true;
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            
        }

        public void Server_DropItem()
        {
        }
        #endregion

    }
}