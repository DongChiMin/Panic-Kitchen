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
        [SerializeField] private Transform _holdPoint;
        private ulong _networkId;

        public ulong NetworkId => _networkId; //ID của client đang cầm vật phẩm
        public bool IsCarrying { get; }  //Kiểm tra xem Carrier có đang cầm vật phẩm hay không
        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }

        public bool CanCarry(ulong clientId)
        {
            return true;
        }

        public Transform Transform => transform; //Lấy transform của Carrier
        #endregion
    }
}
