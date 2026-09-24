

using PanicKitchen.Core;
using PanicKitchen.Network.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.NetworkGameplay
{
    public class CounterTopNetworkAdapter : NetworkBehaviour, ICarrier, IDropper
    {
        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _networkId = NetworkObjectId;
        }

        #region ICarrier Implementation

        public ulong NetworkId => _networkId; //ID của client đang cầm vật phẩm
        public IHoldable CarryingItem => _carryingItem; //Lấy vật phẩm đang được cầm bởi Carrier
        public bool CanDropItem => _carryingItem != null; //Kiểm tra xem Carrier có thể đưa vật phẩm hay không
        public IHoldable ItemToDrop => _carryingItem; //Lấy vật phẩm từ Carrier


        [SerializeField] private Transform _holdPoint;
        private ulong _networkId;
        private IHoldable _carryingItem;
        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }

        public bool CanCarry(IHoldable holdable)
        {
            //Nếu trên bề mặt đang có đĩa, và player gửi nguyên liệu vào đĩa -> có thể carry
            PlateNetworkAdapter plateAdapter = _carryingItem?.GetTransform().GetComponent<PlateNetworkAdapter>();
            if(plateAdapter != null && plateAdapter.CanCarry(holdable))
            {
                return true;
            }

            //Nếu trên bề mặt đang có nồi, và player gửi nguyên liệu vào nồi -> có thể carry
            PotNetworkAdapter potAdapter = _carryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            if(potAdapter != null && potAdapter.CanCarry(holdable))
            {
                return true;
            }

            return _carryingItem == null; //Chỉ cho phép đặt vật phẩm lên nếu Trên Counter chưa có vật phẩm nào
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //Nếu trên bề mặt đang có đĩa, và player gửi nguyên liệu vào đĩa
            PlateNetworkAdapter plateAdapter = _carryingItem?.GetTransform().GetComponent<PlateNetworkAdapter>();
            if(plateAdapter != null && plateAdapter.CanCarry(holdable))
            {
                plateAdapter.Server_CarryItem(holdable);
                return;
            }

            //Nếu trên bề mặt đang có nồi, và player gửi nguyên liệu vào nồi
            PotNetworkAdapter potAdapter = _carryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            if(potAdapter != null && potAdapter.CanCarry(holdable))
            {
                potAdapter.Server_CarryItem(holdable);
                return;
            }

            //Nếu không, gắn holdable lên Counter
            _carryingItem = holdable;

            //Gắn transform vào điểm giữ đồ của Carrier
            holdable.GetTransform().SetParent(transform);
            holdable.GetTransform().localPosition = Vector3.zero + _holdPoint.localPosition;
            holdable.GetTransform().localRotation = Quaternion.identity;
        }

        public void Server_DropItem()
        {
            // Gỡ transform khỏi điểm giữ đồ của Carrier
            _carryingItem.GetTransform().SetParent(null);
            _carryingItem = null;
        }

        public Transform Transform => transform; //Lấy transform của Carrier
        #endregion

    }
}