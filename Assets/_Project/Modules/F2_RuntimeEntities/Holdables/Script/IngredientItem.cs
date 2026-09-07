using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Holdable
{
    public class IngredientItem : MonoBehaviour, IHoldable, IHighlightable
    {
        [Header("Holdable Settings")]
        [SerializeField] private int _networkObjectId;
        [SerializeField] private Rigidbody _rigidbody;
        [SerializeField] private Collider _collider;

        [Header("Highlight")]
        [SerializeField] private Renderer _renderer;
        private MaterialPropertyBlock _propBlock;
        private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
        }

        #region IHoldable implementation        
        public int NetworkObjectId => _networkObjectId;
        public ICarrier CurrentCarrier {get; private set;}

        public bool CanBePickedUp(ulong clientId)
        {
            // Chỉ cho nhặt nếu chưa có ai cầm
            return CurrentCarrier == null;
        }

        public void ClearParent()
        {
            transform.SetParent(null);
        }

        public Transform GetTransform()
        {
            return transform;
        }

        public void OnDropped()
        {
            CurrentCarrier = null;
            // Bật physics và collider khi bị thả
            _rigidbody.isKinematic = false;
            _collider.enabled = true;

            // Gỡ transform khỏi điểm giữ đồ của Carrier
            transform.SetParent(null);
        }

        public void OnPickedUp(ICarrier newCarrier)
        {
            CurrentCarrier = newCarrier;
            // Tắt physics và collider khi được nhặt
            _rigidbody.isKinematic = true;
            _collider.enabled = false;

            //Gắn transform vào điểm giữ đồ của Carrier
            transform.SetParent(newCarrier.GetHoldPoint());
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }
        #endregion

        #region IHighlightable implementation
        public void OnHighlight()
        {
            _renderer.GetPropertyBlock(_propBlock);

            Color emissionColor = Color.yellow * 2f;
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
