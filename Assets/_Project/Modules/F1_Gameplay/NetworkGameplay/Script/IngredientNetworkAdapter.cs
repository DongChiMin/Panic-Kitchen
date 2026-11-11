using PanicKitchen.Feel;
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
    public class IngredientNetworkAdapter : NetworkBehaviour, IHoldable, IChoppable, IThrowable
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
            // Bị despawn khi đang chặt (chặt xong / đổ bỏ) → chắc chắn tắt tiếng dao
            StopChopFeel();
            _carrierRef.OnValueChanged -= OnCarrierChanged;
            _isChopping.OnValueChanged -= OnChoppingChanged;
        }

        private void OnCarrierChanged(NetworkObjectReference previousCarrier, NetworkObjectReference newCarrier)
        {
            GameFeelEvents.Raise(newCarrier.Equals(default) ? FeelEvent.PutDown : FeelEvent.PickUp, transform.position);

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
        public bool IsPickedUp => !_carrierRef.Value.Equals(default);

        public void Server_OnPickedUp(ICarrier newCarrier)
        {
            ulong carrierId = newCarrier.NetworkId;
            if(NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(carrierId, out NetworkObject netObj))
            {
                _carrierRef.Value = new NetworkObjectReference(netObj);
                _inFlight = false;
                return;
            }
            Debug.LogError($"Cannot find NetworkObject for carrierId {carrierId}. Pickup failed.");
        }

        public void Server_OnDropped()
        {
            // Nhớ người vừa thả để không tự bắt lại đồ mình ném
            _carrierRef.Value.TryGet(out _lastCarrier);
            _carrierRef.Value = default;
        }

        public Transform GetTransform()
        {
            return transform;
        }

        #endregion

        #region IThrowable implementation
        public bool CanThrow => !_isChopping.Value;


        public void Server_OnThrown(Vector3 velocity)
        {
            // Đã được thả qua Server_OnDropped; đảm bảo physics bật rồi phóng đi, giữ nguyên thông số Rigidbody của prefab
            _item.Rigidbody.isKinematic = false;
            _item.Collider.enabled = true;
            _item.Rigidbody.linearVelocity = velocity;
            _inFlight = true;
        }

        // Đang bay: chạm player khác (tay trống) thì player đó bắt luôn; chạm bất cứ thứ gì khác thì hết bay.
        private bool _inFlight;
        private NetworkObject _lastCarrier;

        private void OnCollisionEnter(Collision collision)
        {
            if (!IsServer || !_inFlight) return;

            PlayerActionNetworkAdapter player = collision.collider.GetComponentInParent<PlayerActionNetworkAdapter>();
            if (player == null) { _inFlight = false; return; }
            if (player.NetworkObject == _lastCarrier) return;
            if (player.CarryingItem != null) { _inFlight = false; return; }

            Server_OnPickedUp(player);
            player.Server_CarryItem(this);
            if (player.TryGetComponent(out PlayerInputNetworkAdapter input)) input._isCarrying.Value = true;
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

            // Chặt xong: dừng tiếng dao ngay trên mọi máy. Server sẽ despawn nguyên liệu này luôn
            // nên _isChopping không bao giờ về false → nếu không tự dừng, loop "Chop" kêu thêm tới 20s.
            StopChopFeel();
            chopCoroutine = null;

            // Khi hoàn thành, gọi callback
            OnChopCompleted?.Invoke();

            // Reset thanh tiến trình và ẩn canvas
            _currentChopProgress = 0f;
            slider.value = 0f;
            ChopProgressCanvas.SetActive(false);
        }

        private bool _isChopFeelPlaying;

        private void StopChopFeel()
        {
            if (!_isChopFeelPlaying) return;
            _isChopFeelPlaying = false;
            GameFeelEvents.Raise(FeelEvent.ChopStop, transform.position, GetInstanceID());
        }

        private void OnChoppingChanged(bool previousValue, bool newValue)
        {
            if (newValue)
            {
                _isChopFeelPlaying = true;
                GameFeelEvents.Raise(FeelEvent.ChopStart, transform.position, GetInstanceID());
            }
            else
            {
                StopChopFeel();
            }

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