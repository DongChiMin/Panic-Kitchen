using System;
using PanicKitchen.Core;
using PanicKitchen.Item;
using UnityEngine;

namespace PanicKitchen.Stations
{
    public class IngredientCrate : MonoBehaviour, IHighlightable, ICarrier
    {
        public event Action<IngredientCrate> ItemRequested;
        public IngredientSO IngredientData => _ingredientData;
        public bool IsBeingDisable => false;

        [Header("Data")]
        [SerializeField] private IngredientSO _ingredientData;

        public void SetNetworkId(ulong networkId)
        {
            _networkId = networkId;
        }

        void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
        }

        #region ICarrier Implementation

        public ulong NetworkId => _networkId;

        public bool IsCarrying => _carryingItem != null;

        public IHoldable CarryingItem => _carryingItem;

        public bool CanGiveItem => true;    //Thùng này có thể spawn vật phẩm

        public IHoldable ItemToGive => GetItemToGive();

        public Transform Transform => transform;

        [SerializeField] private Transform _holdPoint;
        private IHoldable _carryingItem;
        private ulong _networkId;
        
        public bool CanCarry(IHoldable holdable)
        {
            return _carryingItem == null;   //Chỉ cho phép cầm vật phẩm nếu trên thùng chưa có vật phẩm
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            _carryingItem = holdable;

            //Gắn transform vào điểm giữ đồ của Carrier
            holdable.GetTransform().SetParent(transform);
            holdable.GetTransform().localPosition = Vector3.zero + _holdPoint.localPosition;
            holdable.GetTransform().localRotation = Quaternion.identity;
        }

        public void Server_DropItem()
        {
            if(_carryingItem == null) return;

            // Gỡ transform khỏi điểm giữ đồ của Carrier
            _carryingItem.GetTransform().SetParent(null);
            _carryingItem = null;
        }

        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }

        private IHoldable GetItemToGive()
        {
            if (_carryingItem != null)
            {
                return _carryingItem;
            }
            else
            {
                ItemRequested?.Invoke(this);
                return _carryingItem;
            }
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
    }
}
