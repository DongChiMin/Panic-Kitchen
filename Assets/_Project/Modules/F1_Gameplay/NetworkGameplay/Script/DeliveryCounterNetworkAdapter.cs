

using System;
using PanicKitchen.Core;
using PanicKitchen.Network.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.NetworkGameplay
{
    public class DeliveryCounterNetworkAdapter : NetworkBehaviour, ICarrier
    {
        public static DeliveryCounterNetworkAdapter Instance { get; private set; }
        public event Action<PlateNetworkAdapter> OnPlateDelivered;
        [SerializeField] private Transform _holdPoint;
        
        private ulong _networkId;
        private IHoldable _carryingItem;

        void Awake()
        {
            if(Instance != null && Instance != this)
            {
                Debug.LogWarning($"DeliveryCounterNetworkAdapter: An instance already exists. Destroying the new instance on {gameObject.name}");
                Destroy(this);
                return;
            }
            Instance = this;
        }


        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _networkId = NetworkObjectId;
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
            return _holdPoint;
        }

        public bool CanCarry(IHoldable holdable)
        {
            if(holdable == null) return false;

            //Chỉ cho phép nếu người chơi đang cầm đĩa
            PlateNetworkAdapter plateAdapter = holdable.GetTransform().GetComponent<PlateNetworkAdapter>();
            if(plateAdapter != null)
            {
                return true;
            }
            return false;
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //phát event nhận đĩa món ăn
            holdable.GetTransform().TryGetComponent(out PlateNetworkAdapter plateAdapter);
            if(plateAdapter != null)
            {
                OnPlateDelivered?.Invoke(plateAdapter);
                //xóa đĩa
                plateAdapter.Server_DropItem();    //Loại bỏ món ăn trên đĩa
                NetworkItemSpawner.Instance.Server_DespawnItem(holdable.GetTransform().gameObject);
            }

            else Debug.Log("DeliveryCounterNetworkAdapter: Server_CarryItem called, but this counter does not support carrying items.");
        }

        public void Server_DropItem()
        {
            Debug.Log("DeliveryCounterNetworkAdapter: Server_DropItem called, but this counter does not support dropping items.");
        }
        #endregion

    }
}