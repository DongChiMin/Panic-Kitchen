using PanicKitchen.Core;
using PanicKitchen.Player;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public partial class PlayerActionNetworkAdapter : NetworkBehaviour, ICarrier
    {
        #region Properties
        public HoldableZone HoldableZone => _holdableZone;
        public InteractableZone InteractableZone => _interactableZone;
        public CarrierZone CarrierZone => _carrierZone;

        [SerializeField] private HoldableZone _holdableZone;
        [SerializeField] private InteractableZone _interactableZone;
        [SerializeField] private CarrierZone _carrierZone;
        [SerializeField] private Transform _holdPoint;

        [Header("DEBUG")]
        [SerializeField] private bool _isOwner;
        [SerializeField] private bool _isCarrying;

        private ulong _networkId;
        private IHoldable _carryingItem;
        #endregion

        #region Public Method
        public void SetNetworkId(ulong networkId)
        {
            _networkId = networkId;
        }

        public void SetIsOwner(bool isOwner)
        {
            _isOwner = isOwner;

            _holdableZone.ToggleHighlight(isOwner);
            _holdableZone.enabled = isOwner;

            _interactableZone.ToggleHighlight(isOwner);
            _interactableZone.enabled = isOwner;

            _carrierZone.ToggleHighlight(isOwner);
            _carrierZone.enabled = isOwner;
        }

        public void SetCarryingState(bool isCarrying)
        {
            _isCarrying = isCarrying;

            // Nếu đang cầm vật phẩm, tắt highlight của vùng tương tác để tránh nhầm lẫn
            if(_isOwner) _holdableZone.ToggleHighlight(!isCarrying);
        }
        #endregion
        
        #region ICarrier Implementation
        public ulong NetworkId => _networkId;
        public bool IsCarrying => _isCarrying;
        public IHoldable CarryingItem => _carryingItem;
        public Transform Transform => Transform;
        public bool CanGiveItem => false;  // Không cho phép player đưa vật phẩm cho người khác
        public IHoldable ItemToGive => null;
        public bool IsBeingDisable => false; // Player không bị vô hiệu hóa trong gameplay

        public bool CanCarry(IHoldable holdable)
        {
            return true;
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //gán carryingItem
            _carryingItem = holdable;

            //Gắn transform vào điểm giữ đồ của Carrier
            holdable.GetTransform().SetParent(transform);
            holdable.GetTransform().localPosition = Vector3.zero + _holdPoint.localPosition;
            holdable.GetTransform().localRotation = Quaternion.identity;

            return;
        }

        public void Server_DropItem()
        {
            // Gỡ transform khỏi điểm giữ đồ của Carrier
            _carryingItem.GetTransform().SetParent(null);
            _carryingItem = null;
        }

        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }

        #endregion
    }
}