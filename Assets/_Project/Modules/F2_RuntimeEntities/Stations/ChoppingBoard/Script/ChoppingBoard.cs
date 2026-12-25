using System;
using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Stations
{
    [RequireComponent(typeof(HighlightEmission))]
    public class ChoppingBoard : MonoBehaviour, ICarrier, IDropper, IHighlightable, IInteractable
    {
        public void SetNetworkId(ulong networkId)
        {
            _networkId = networkId;
        }

        void Awake()
        {
            _isInteracting = false;
            _highlight = GetComponent<HighlightEmission>();
        }

        #region ICarrier Implementation

        public ulong NetworkId => _networkId;
        public IHoldable CarryingItem => _carryingItem;
        public Transform Transform => transform;

        [SerializeField] private Transform _holdPoint;
        private IHoldable _carryingItem;
        private ulong _networkId;

        public bool CanCarry(IHoldable holdable)
        {
            IChoppable choppable = holdable.GetTransform().GetComponent<IChoppable>();
            if(choppable != null && choppable.CanBeChopped && _carryingItem == null)
            {
                return true;   //Chỉ cho phép cầm vật phẩm nếu vật phẩm đó là Choppable và trên thớt chưa có vật phẩm
            }
            return false;
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            _carryingItem = holdable;
            _currentChoppableItem = holdable.GetTransform().TryGetComponent(out IChoppable choppable) ? choppable : null;

            //Gắn transform vào điểm giữ đồ của Carrier
            holdable.GetTransform().SetParent(transform);
            holdable.GetTransform().localPosition = Vector3.zero + _holdPoint.localPosition;
            holdable.GetTransform().localRotation = Quaternion.identity;
        }

        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }
        #endregion

        #region IDropper Implementation
        public bool CanDropItem => _carryingItem != null;
        public IHoldable ItemToDrop => _carryingItem;

        public void Server_DropItem()
        {
            if(_carryingItem == null) return;

            // Người khác lấy đồ đi giữa lúc đang chặt: dừng chặt trước, nếu không thớt kẹt ở trạng thái "đang chặt"
            // và lúc chặt xong sẽ gọi vào thớt trống. (Chặt xong bình thường thì _isInteracting đã là false.)
            if(_isInteracting) Server_StopInteract();

            // Gỡ transform khỏi điểm giữ đồ của Carrier
            _carryingItem.GetTransform().SetParent(null);
            _carryingItem = null;

            _currentChoppableItem = null;
        }
        #endregion

        #region IHighlightable Implementation
        private HighlightEmission _highlight;

        public void OnHighlight() => _highlight.OnHighlight();
        public void OnUnhighlight() => _highlight.OnUnhighlight();
        #endregion


        [Header("Visual")]
        [Tooltip("Mesh dao trên thớt: ẩn khi nhân vật đang chặt (dao trên tay), hiện lại khi không dùng")]
        [SerializeField] private GameObject _knife;

        [Header("Debug")]
        public Action<ChoppingBoard> OnChopCompleted;
        public Action<bool> OnInteractingChanged;
        private IChoppable _currentChoppableItem;
        [SerializeField] private bool _isInteracting = false;

        public void SetKnifeVisible(bool visible)
        {
            if(_knife != null) _knife.SetActive(visible);
        }

        private void SetInteracting(bool isInteracting)
        {
            if(_isInteracting == isInteracting) return;

            _isInteracting = isInteracting;
            OnInteractingChanged?.Invoke(isInteracting);
        }

        #region IInteractable Implementation

        public bool IsInteracting => _isInteracting;
        public PlayerInteractionType InteractionType => PlayerInteractionType.Chop;
        public Transform GetTransform() => transform;


        public bool CanInteract(ulong clientId)
        {
            _currentChoppableItem = null;

            if(_carryingItem == null) return false;

            _currentChoppableItem = _carryingItem.GetTransform().GetComponent<IChoppable>();


            return _currentChoppableItem != null &&
           _currentChoppableItem.CanBeChopped;
        }

        public void Server_StartInteract()
        {
            if(_currentChoppableItem != null && _currentChoppableItem.CanBeChopped)
            {

                SetInteracting(true);
                _currentChoppableItem.Server_Chop(() =>
                {
                    SetInteracting(false);
                    OnChopCompleted?.Invoke(this);   //Gọi sự kiện OnChopCompleted của thùng
                });   //Gọi hàm Server_Chop() của vật phẩm trên thùng
            }
        }

        public void Server_StopInteract()
        {
            if(_currentChoppableItem != null)
            {
                SetInteracting(false);
                _currentChoppableItem.Server_StopChop();
            }
            //Vì chỉ stopInteract, vật phẩm vẫn còn nằm trên Board nên ko cần gán null
        }
        #endregion


    }
}
