using PanicKitchen.Core;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class StoveStationNetworkAdapter : NetworkBehaviour, ICarrier, IDropper
    {
        [SerializeField] private Transform _holdPoint;
        private ulong _networkId;
        private IHoldable _carryingItem;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _networkId = NetworkObjectId;
        }

        #region ICarrier Implementation
        public ulong NetworkId => _networkId;
        public IHoldable CarryingItem => _carryingItem;
        public Transform Transform => transform;
        
        public bool CanCarry(IHoldable holdable)
        {
            //Nếu holdable là nguyên liệu, và trên bề mặt đang có nồi
            PotNetworkAdapter carryingPot = _carryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            if(carryingPot != null)
            {
                return carryingPot.CanCarry(holdable);
            }

            //Ngoài ra nếu không phải nồi thì ko carry được
            PotNetworkAdapter incomingPot = holdable.GetTransform().GetComponent<PotNetworkAdapter>();
            if(incomingPot == null)
            {
                return false;
            }

            return _carryingItem == null; //Chỉ cho phép đặt vật phẩm lên nếu Trên Counter chưa có vật phẩm nào
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //Nếu trên bề mặt đang có nồi, và player gửi nguyên liệu vào nồi
            PotNetworkAdapter potAdapter = _carryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            if(potAdapter != null && potAdapter.CanCarry(holdable))
            {
                potAdapter.Server_CarryItem(holdable);
            }
            //Nếu không, gắn holdable (Nồi) lên Counter
            else
            {
                _carryingItem = holdable;

                //Gắn transform vào điểm giữ đồ của Carrier
                holdable.GetTransform().SetParent(transform);
                holdable.GetTransform().localPosition = Vector3.zero + _holdPoint.localPosition;
                holdable.GetTransform().localRotation = Quaternion.identity;
            }

            Invoke(nameof(PotCook), 0.1f); //Đợi 1 frame để nồi nhận nguyên liệu trước khi bắt đầu nấu
        }

        private void PotCook()
        {
            //Nếu nồi có nhiều hơn 1 nguyên liệu -> ra lệnh cho nồi tự nấu
            PotNetworkAdapter carryingPot = _carryingItem.GetTransform().GetComponent<PotNetworkAdapter>();
            if (carryingPot != null && carryingPot.IsCarrying)
            {
                carryingPot.Server_StartCooking();
            }
        }

        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }
        #endregion

        #region IDropper Implementation
        public bool CanDropItem => true;
        public IHoldable ItemToDrop => _carryingItem;

        public void Server_DropItem()
        {
            //Nếu đang có nồi, ra lệnh cho nồi dừng nấu
            PotNetworkAdapter carryingPot = _carryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            if (carryingPot != null)
            {
                carryingPot.Server_StopCooking();
            }
            
           // Gỡ transform khỏi điểm giữ đồ của Carrier
            _carryingItem.GetTransform().SetParent(null);
            _carryingItem = null;
        }
        #endregion
    }
}