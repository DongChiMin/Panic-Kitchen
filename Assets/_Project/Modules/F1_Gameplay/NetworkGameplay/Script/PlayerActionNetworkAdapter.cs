using PanicKitchen.Core;
using PanicKitchen.Player;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public partial class PlayerActionNetworkAdapter : NetworkBehaviour, ICarrier, IDropper
    {
        #region Properties
        public ObjectDetector ObjectDetector => _objectDetector;

        [SerializeField] private ObjectDetector _objectDetector;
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

            _objectDetector.ToggleHighlight(isOwner);
        }

        public void SetCarryingState(bool isCarrying)
        {
            _isCarrying = isCarrying;

            // Nếu đang cầm vật phẩm, tắt highlight của vùng tương tác để tránh nhầm lẫn
            // if(_isOwner) _objectDetector.ToggleHighlight(!isCarrying);
        }
        #endregion
        
        #region ICarrier Implementation
        public ulong NetworkId => _networkId;
        public bool IsCarrying => _isCarrying;
        public IHoldable CarryingItem => _carryingItem;
        public Transform Transform => Transform;

        public bool CanCarry(IHoldable holdable)
        {
            return true;
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //gán carryingItem
            _carryingItem = holdable;

            //Gắn transform vào điểm giữ đồ của Carrier
            Transform heldTransform = holdable.GetTransform();
            // Keep the NetworkObject under the player NetworkObject, while matching the
            // dedicated socket. Parenting directly to a non-networked child is not
            // reliably reproduced on remote clients by Netcode.
            heldTransform.SetParent(transform, false);
            heldTransform.localPosition = transform.InverseTransformPoint(_holdPoint.position);
            heldTransform.localRotation = Quaternion.Inverse(transform.rotation) * _holdPoint.rotation;

            return;
        }

        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }

        #endregion

        #region IDropper Implementation
        public bool CanDropItem => false;  // Không cho phép player đưa vật phẩm cho người khác
        public IHoldable ItemToDrop => null;

        public void Server_DropItem()
        {
            // Gỡ transform khỏi điểm giữ đồ của Carrier
            _carryingItem.GetTransform().SetParent(null);
            _carryingItem = null;
        }
        #endregion
    }
}
