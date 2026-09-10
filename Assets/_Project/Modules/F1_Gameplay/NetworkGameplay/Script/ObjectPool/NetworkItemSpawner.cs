// Thuộc Assembly: PanicKitchen.Network.Gameplay
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using PanicKitchen.Core;

namespace PanicKitchen.Network.Gameplay
{
    public class NetworkItemSpawner : NetworkBehaviour
    {
        public static NetworkItemSpawner Instance { get; private set; }

        private readonly Dictionary<GameObject, NetworkObjectPool> _pools = new Dictionary<GameObject, NetworkObjectPool>();

        private void Awake()
        {
            Instance = this;
        }

        public void RegisterPrefab(GameObject prefab, int prewarmSize = 10)
        {
            if (prefab == null || _pools.ContainsKey(prefab)) return;

            GameObject poolGO = new GameObject($"Pool_{prefab.name}");
            poolGO.transform.SetParent(transform);

            NetworkObjectPool pool = poolGO.AddComponent<NetworkObjectPool>();
            pool.Initialize(prefab, prewarmSize);

            _pools.Add(prefab, pool);
        }

        /// <summary>
        /// Hàm đại diện duy nhất để Spawn bất kỳ Item nào qua Mạng
        /// </summary>
        public GameObject Server_SpawnItem(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (!IsServer) return null;

            if (!_pools.ContainsKey(prefab))
            {
                RegisterPrefab(prefab, 5); // Tự động đăng ký nếu chưa có
            }

            // 1. Rút từ Pool ra
            NetworkPoolableObject poolable = _pools[prefab].Get(position, rotation);
            NetworkObject netObj = poolable.GetComponent<NetworkObject>();

            // 2. Spawn qua mạng bằng NGO (Không dùng Handler, chỉ dùng Spawn chuẩn)
            if (!netObj.IsSpawned)
            {
                netObj.Spawn(true);
            }

            return netObj.gameObject;
        }

        /// <summary>
        /// Hàm Despawn tập trung
        /// </summary>
        public void Server_DespawnItem(GameObject item)
        {
            if (!IsServer || item == null) return;

            if (item != null && item.TryGetComponent(out NetworkPoolableObject poolable))
            {
                poolable.DespawnSelf();
            }
        }
    }
}