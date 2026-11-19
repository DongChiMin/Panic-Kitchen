// Thuộc Assembly: PanicKitchen.Network.Gameplay
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using PanicKitchen.Core;
using System.Collections;
using System;

namespace PanicKitchen.Network.Gameplay
{
    public class NetworkItemSpawner : NetworkBehaviour
    {
        [SerializeField] private NetworkObjectPool _poolPrefab;
        public static NetworkItemSpawner Instance { get; private set; }

        private readonly Dictionary<GameObject, NetworkObjectPool> _pools = new Dictionary<GameObject, NetworkObjectPool>();
        private int _pendingRegistrations;
        public bool HasPendingRegistrations => _pendingRegistrations > 0;

        private void Awake()
        {
            Instance = this;
        }

        public void RegisterPrefab(GameObject prefab, int prewarmSize = 10, Action OnComplete = null)
        {
            StartCoroutine(RegisterPrefabDelay(prefab, prewarmSize, OnComplete));
        }
        
        IEnumerator RegisterPrefabDelay(GameObject prefab, int prewarmSize = 10, Action OnComplete = null)
        {
            _pendingRegistrations++;
            try
            {
                if(NetworkManager.Singleton.IsServer == false) yield break;

                yield return null;
                if (prefab == null) yield break;

                NetworkObjectPool pool = _pools.ContainsKey(prefab) ? _pools[prefab] : null;
                if (pool == null)
                {
                    pool = Instantiate(_poolPrefab, transform);
                    _pools.Add(prefab, pool);
                }

                NetworkObject netObj = pool.GetComponent<NetworkObject>();
                if (!netObj.IsSpawned)
                {
                    netObj.Spawn();
                    netObj.TrySetParent(transform);
                    pool.name = $"Pool_{prefab.name}";
                }

                pool.Initialize(prefab, prewarmSize);

                OnComplete?.Invoke();
            }
            finally
            {
                _pendingRegistrations--;
            }
        }

        public GameObject Server_SpawnItem(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            GameObject objToSpawn = null;

            if (!IsServer) return null;

            if (!_pools.ContainsKey(prefab))
            {
                RegisterPrefab(prefab, 5, OnComplete: () =>
                {
                    objToSpawn = GetFromPool(prefab, position, rotation);
                }); // Tự động đăng ký nếu chưa có
            }
            else
            {
                objToSpawn = GetFromPool(prefab, position, rotation);
            }

            return objToSpawn;
        }

        public void Server_DespawnItem(GameObject item)
        {
            if (!IsServer || item == null)
            {
                Debug.LogWarning("NetworkItemSpawner: Cannot despawn item. Either not server or item is null.");
                return;
            }

            if (item != null && item.TryGetComponent(out NetworkPoolableObject poolable))
            {
                poolable.DespawnSelf();
            }
        }

        private GameObject GetFromPool(GameObject prefab, Vector3 position, Quaternion rotation)
        {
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
    }
}
