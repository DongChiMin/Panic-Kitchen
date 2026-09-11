using System;
using PanicKitchen.Core;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class PlateNetworkAdapter : NetworkBehaviour, IHoldable
    {

        #region Holdable 
        [SerializeField] private Plate _plate;
        NetworkVariable<NetworkObjectReference> _carrierRef = new NetworkVariable<NetworkObjectReference>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            // Nếu là Client: Tắt mô phỏng vật lý chủ động để không bị lệch với Server
            if (!IsServer)
            {
                _plate.Rigidbody.isKinematic = true;
            }

            _carrierRef.OnValueChanged += OnCarrierChanged;
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            _carrierRef.OnValueChanged -= OnCarrierChanged;
        }

        private void OnCarrierChanged(NetworkObjectReference previousCarrier, NetworkObjectReference newCarrier)
        {
            //Nếu newCarrier khác null, -> vật phẩm được nhặt
            if (!newCarrier.Equals(default))
            {
                // Nếu vật phẩm được nhặt, Tắt physics và collider
                _plate.Rigidbody.isKinematic = true;
                _plate.Collider.enabled = false;
                
            }
            else
            {
                // Nếu vật phẩm bị thả, bật physics và collider
                _plate.Rigidbody.isKinematic = false;
                _plate.Collider.enabled = true;
            }
        }

        #region IHoldable implementation
        public bool IsPickedUp => !_carrierRef.Value.Equals(default);

        public Action<IHoldable> OnDespawn { get; set; }

        public bool CanBePickedUp(ulong clientId)
        {
            return _carrierRef.Value.Equals(default);
        }

        public void ClearParent()
        {
            transform.SetParent(null);
        }

        public Transform GetTransform()
        {
            return transform;
        }

        public void Server_OnDropped()
        {
            _carrierRef.Value = default;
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
        #endregion
        #endregion
    }
}