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
    public class IngredientNetworkAdapter : NetworkBehaviour, IHoldable, IChoppable
    {
        public IngredientSO IngredientData => _data;
        public PreparationState IngredientState => _itemState;
        [SerializeField] private IngredientSO _data;

        #region Holdable
        [SerializeField] private IngredientItem _item;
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
            OnDespawn?.Invoke(this);
        }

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

        #region IHoldable implementation
        public event Action<IHoldable> OnDespawn; //Sự kiện được gọi khi vật phẩm bị hủy (despawn) khỏi mạng
        public bool IsPickedUp => !_carrierRef.Value.Equals(default);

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
        #endregion

        #region Chop 
        [Header("Choppable Settings")]

        public Action OnChopCompleted;

        [SerializeField] private GameObject ChopProgressCanvas;
        [SerializeField] private Slider slider;
        [SerializeField] private PreparationState _itemState;
        private Coroutine chopCoroutine;
        private float _currentChopProgress = 0f;
        
        NetworkVariable<bool> _isChopping = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        IEnumerator ChopCoroutine()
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
                chopCoroutine = StartCoroutine(ChopCoroutine());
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
            this.OnChopCompleted = OnChopCompleted;
            _isChopping.Value = true;
        }

        public void Server_StopChop()
        {
            _isChopping.Value = false;
        }
        #endregion
        #endregion
    }
}