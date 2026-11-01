using System;
using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Stations
{
    public class ChoppingBoard : MonoBehaviour, ICarrier, IDropper, IHighlightable, IInteractable
    {
        public void SetNetworkId(ulong networkId)
        {
            _networkId = networkId;
        }
        
        void Awake()
        {
            _isInteracting = false;
            _propBlock = new MaterialPropertyBlock();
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

            // Gỡ transform khỏi điểm giữ đồ của Carrier
            _carryingItem.GetTransform().SetParent(null);
            _carryingItem = null;

            _currentChoppableItem = null;
        }
        #endregion

        #region IHighlightable Implementation
        [Header("Highlight")]
        [SerializeField] private Renderer _renderer;
        [SerializeField] private Color _highlightColor = Color.yellow;
        private MaterialPropertyBlock _propBlock;
        private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

        public void OnHighlight()
        {            
            _renderer.GetPropertyBlock(_propBlock);

            Color emissionColor = _highlightColor;
            _propBlock.SetColor(EmissionColorID, emissionColor);

            _renderer.SetPropertyBlock(_propBlock);
        }

        public void OnUnhighlight()
        {
            
            _renderer.GetPropertyBlock(_propBlock);

            Color emissionColor = Color.black;
            _propBlock.SetColor(EmissionColorID, emissionColor);

            _renderer.SetPropertyBlock(_propBlock);
        }
        #endregion


        [Header("Debug")]
        public Action<ChoppingBoard> OnChopCompleted;
        private IChoppable _currentChoppableItem;
        [SerializeField] private bool _isInteracting = false;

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
                
                _isInteracting = true;
                _currentChoppableItem.Server_Chop(() =>
                {
                    _isInteracting = false;
                    OnChopCompleted?.Invoke(this);   //Gọi sự kiện OnChopCompleted của thùng
                });   //Gọi hàm Server_Chop() của vật phẩm trên thùng
            }
        }

        public void Server_StopInteract()
        {
            if(_currentChoppableItem != null)
            {
                _isInteracting = false;
                _currentChoppableItem.Server_StopChop();
            }
            //Vì chỉ stopInteract, vật phẩm vẫn còn nằm trên Board nên ko cần gán null
        }
        #endregion


    }
}
