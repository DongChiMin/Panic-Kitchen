using PanicKitchen.Player;
using Unity.Netcode;
using UnityEngine;
using PanicKitchen.Holdable;
using PanicKitchen.Core;

namespace PanicKitchen.Network.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    public class IngredientNetworkAdapter : NetworkBehaviour, IHoldable, IHighlightable
    {
        [SerializeField] private IngredientItem _item;

        #region IHoldable implementation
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
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            _carrierRef.OnValueChanged -= OnCarrierChanged;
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
            if (newCarrier.TryGet(out NetworkObject carrierNetObj))
            {
                // Nếu vật phẩm được nhặt, Tắt physics và collider
                _item.Rigidbody.isKinematic = true;
                _item.Collider.enabled = false;

                //Gắn transform vào điểm giữ đồ của Carrier
                if (carrierNetObj.TryGetComponent<ICarrier>(out var carrier))
                {
                    transform.SetParent(carrierNetObj.transform);
                    transform.localPosition = Vector3.zero + carrier.GetHoldPoint().localPosition;
                    transform.localRotation = Quaternion.identity;
                    return;
                }
                
                Debug.LogError($"Carrier NetworkObject does not have an ICarrier component. Cannot attach item.");
            }
            else
            {
                // Nếu vật phẩm bị thả, bật physics và collider
                _item.Rigidbody.isKinematic = false;
                _item.Collider.enabled = true;

                // Gỡ transform khỏi điểm giữ đồ của Carrier
                transform.SetParent(null);
            }
        }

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

        #endregion
    }
}