using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Stations
{
    public class CounterTop : MonoBehaviour, IHighlightable, ICarrier
    {

        #region IHighlightable Implementation
        [Header("Highlight")]
        [SerializeField] private Renderer _renderer;
        [SerializeField] private Color _highlightColor = Color.yellow;
        private MaterialPropertyBlock _propBlock;
        private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
        }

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

        #region ICarrier Implementation

        public ulong NetworkId => _networkId; //ID của client đang cầm vật phẩm
        public bool IsCarrying => _carryingItem != null;  //Kiểm tra xem Carrier có đang cầm vật phẩm hay không
        public IHoldable CarryingItem => _carryingItem; //Lấy vật phẩm đang được cầm bởi Carrier
        public bool CanGiveItem => _carryingItem != null; //Kiểm tra xem Carrier có thể đưa vật phẩm hay không
        public IHoldable ItemToGive => _carryingItem; //Lấy vật phẩm từ Carrier
        public bool IsBeingDisable => false;


        [SerializeField] private Transform _holdPoint;
        private ulong _networkId;
        private IHoldable _carryingItem;
        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }

        public bool CanCarry(IHoldable holdable)
        {
            return _carryingItem == null; //Chỉ cho phép đặt vật phẩm lên nếu Trên Counter chưa có vật phẩm nào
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
            // Gỡ transform khỏi điểm giữ đồ của Carrier
            _carryingItem.GetTransform().SetParent(null);
            _carryingItem = null;
        }

        public Transform Transform => transform; //Lấy transform của Carrier
        #endregion
    }
}
