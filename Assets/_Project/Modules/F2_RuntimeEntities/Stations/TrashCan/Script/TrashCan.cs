using System;
using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Stations
{
    public class TrashCan : MonoBehaviour, IHighlightable, ICarrier
    {
        public void SetNetworkId(ulong networkId)
        {
            _networkId = networkId;
        }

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


        public event Action<IHoldable> ItemReceived;

        #region ICarrier Implementation

        public ulong NetworkId => _networkId; //ID của client đang cầm vật phẩm
        public bool IsCarrying => false;  //Kiểm tra xem Carrier có đang cầm vật phẩm hay không
        public IHoldable CarryingItem => null; //Lấy vật phẩm đang được cầm bởi Carrier
        public bool CanGiveItem => false; //TrashCan không đưa vật phẩm cho người chơi
        public IHoldable ItemToGive => null; //TrashCan không đưa vật phẩm cho người chơi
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
            return true; //TrashCan có thể nhận bất kỳ vật phẩm nào từ người chơi
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //Gắn transform vào điểm giữ đồ của Carrier
            holdable.GetTransform().SetParent(transform);
            holdable.GetTransform().localPosition = Vector3.zero + _holdPoint.localPosition;
            holdable.GetTransform().localRotation = Quaternion.identity;

            //Thông báo đã nhận item để network xóa
            ItemReceived.Invoke(holdable);
        }

        public void Server_DropItem()
        {
            Debug.LogError("TrashCan không thể thả vật phẩm");
        }

        public Transform Transform => transform; //Lấy transform của Carrier
        #endregion
    }
}
