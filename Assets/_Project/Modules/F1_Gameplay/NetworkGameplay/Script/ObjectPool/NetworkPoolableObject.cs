// Thuộc Assembly: PanicKitchen.Network.Gameplay
using Unity.Netcode;
using UnityEngine;
using System;

namespace PanicKitchen.Network.Gameplay
{
    public class NetworkPoolableObject : NetworkBehaviour
    {
        public event Action<NetworkPoolableObject> OnDespawnToPool;

        // Được gọi trên Server khi muốn thu hồi item về Pool
        public void DespawnSelf()
        {
            if (!IsServer) return;
            
            // Tắt Synchronize trên mạng trước khi giấu đi
            GetComponent<NetworkObject>().Despawn(false); 
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            // Khi bị Despawn, thông báo cho Pool biết để đưa về Queue
            OnDespawnToPool?.Invoke(this);
        }
    }
}