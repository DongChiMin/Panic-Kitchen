using PanicKitchen.Player;
using Unity.Netcode;
using UnityEngine;
using PanicKitchen.Holdable;
using PanicKitchen.Core;
using System;
using PanicKitchen.Item;
using UnityEngine.UI;
using System.Collections;

namespace PanicKitchen.Network.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    public class IngredientNetworkAdapter : NetworkBehaviour, IHoldable, IHighlightable, IChoppable
    {
        public IngredientSO IngredientData => _data;
        
        [SerializeField] private IngredientItem _item;
        [SerializeField] private IngredientSO _data;

        #region IHoldable implementation
        public Action<IHoldable> OnDespawn { get; set; }  //Sự kiện được gọi khi vật phẩm bị hủy (despawn) khỏi mạng
        public bool IsPickedUp => !_carrierRef.Value.Equals(default);
        NetworkVariable<NetworkObjectReference> _carrierRef = new NetworkVariable<NetworkObjectReference>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            // Nếu là Client: Tắt mô phỏng vật lý chủ động để không bị lệch với Server
            if (!IsServer)
            {
                _item.Rigidbody.isKinematic = true;
            }

            _carrierRef.OnValueChanged += OnCarrierChanged;
            _isChopping.OnValueChanged += OnChoppingChanged;
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            _carrierRef.OnValueChanged -= OnCarrierChanged;
            _isChopping.OnValueChanged -= OnChoppingChanged;
        }


        public bool CanBePickedUp(ulong clientId)
        {
            // Kiểm tra xem clientId có phải là chủ sở hữu hiện tại của vật phẩm hay không
            return _carrierRef.Value.Equals(default);
        }

        public void Server_OnPickedUp(ICarrier newCarrier)
        {
            ulong carrierId = newCarrier.NetworkId;
            if(NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(carrierId, out NetworkObject netObj))
            {
                _carrierRef.Value = new NetworkObjectReference(netObj);
                return;
            }
            Debug.LogError($"Cannot find NetworkObject for carrierId {carrierId}. Pickup failed.");
        }

        public void Server_OnDropped()
        {
            _carrierRef.Value = default;
        }

        public Transform GetTransform()
        {
            return transform;
        }

        public void ClearParent()
        {
            transform.SetParent(null);
        }

        #endregion

        #region Private methods
        private void OnCarrierChanged(NetworkObjectReference previousCarrier, NetworkObjectReference newCarrier)
        {
            //Nếu newCarrier khác null, -> vật phẩm được nhặt
            if (!newCarrier.Equals(default))
            {
                // Nếu vật phẩm được nhặt, Tắt physics và collider
                _item.Rigidbody.isKinematic = true;
                _item.Collider.enabled = false;
                
            }
            else
            {
                // Nếu vật phẩm bị thả, bật physics và collider
                _item.Rigidbody.isKinematic = false;
                _item.Collider.enabled = true;
            }
        }
        #endregion

        #region IHighlightable implementation
        [Header("Highlight")]
        [SerializeField] private Renderer _renderer;
        private MaterialPropertyBlock _propBlock;
        private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
        }

        public void OnHighlight()
        {
            if(!_renderer) return;

            _renderer.GetPropertyBlock(_propBlock);

            Color emissionColor = Color.yellow * 2f;
            _propBlock.SetColor(EmissionColorID, emissionColor);

            _renderer.SetPropertyBlock(_propBlock);
        }

        public void OnUnhighlight()
        {
            if(!_renderer) return;
            
            _renderer.GetPropertyBlock(_propBlock);

            Color emissionColor = Color.black;
            _propBlock.SetColor(EmissionColorID, emissionColor);

            _renderer.SetPropertyBlock(_propBlock);
        }

        #endregion

        [Header("Choppable Settings")]

        public Action OnChopCompleted;

        [SerializeField] private GameObject ChopProgressCanvas;
        [SerializeField] private Slider slider;
        [SerializeField] private PreparationState _itemState;
        private Coroutine chopCoroutine;
        private float _currentChopProgress = 0f;
        
        NetworkVariable<bool> _isChopping = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        IEnumerator ChopCoroutine(Action OnChopCompleted)
        {
            ChopProgressCanvas.SetActive(true);

            while (_currentChopProgress < _data.defaultChopTime)
            {
                _currentChopProgress += Time.deltaTime;
                slider.value = _currentChopProgress / _data.defaultChopTime;
                yield return null;
            }

            // Khi hoàn thành, gọi callback
            OnChopCompleted?.Invoke();

            // Reset thanh tiến trình và ẩn canvas
            _currentChopProgress = 0f;
            slider.value = 0f;
            ChopProgressCanvas.SetActive(false);
        }

        private void OnChoppingChanged(bool previousValue, bool newValue)
        {
            if (newValue)
            {
                if(chopCoroutine != null)
                {
                    StopCoroutine(chopCoroutine);
                }
                chopCoroutine = StartCoroutine(ChopCoroutine(OnChopCompleted));
            }
            else
            {
                if(chopCoroutine != null)
                {
                    StopCoroutine(chopCoroutine);
                    chopCoroutine = null;
                }
            }
        }

        #region IChoppable implementation
        public bool CanBeChopped => _data.canBeChopped && _itemState == PreparationState.Raw && !_isChopping.Value;
        public void Server_Chop(Action OnChopCompleted)
        {
            _isChopping.Value = true;
            this.OnChopCompleted = OnChopCompleted;
        }

        public void Server_StopChop()
        {
            _isChopping.Value = false;
        }
        #endregion

    }
}