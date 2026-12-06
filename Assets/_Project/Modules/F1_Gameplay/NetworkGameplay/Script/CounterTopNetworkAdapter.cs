

using PanicKitchen.Core;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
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
            Transform itemTransform = holdable.GetTransform();
            // NGO captures the item's pose when the parent changes.
            itemTransform.SetPositionAndRotation(_holdPoint.position, _holdPoint.rotation);
            itemTransform.SetParent(transform, true);

            // Discard interpolation samples from the previous carrier or flight.
            if (itemTransform.TryGetComponent(out NetworkTransform sync) && sync.CanCommitToTransform)
            {
                sync.Teleport(
                    sync.InLocalSpace ? itemTransform.localPosition : itemTransform.position,
                    sync.InLocalSpace ? itemTransform.localRotation : itemTransform.rotation,
                    itemTransform.localScale);
            }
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
