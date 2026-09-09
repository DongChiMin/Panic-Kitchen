using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class NetworkObjectPool : MonoBehaviour, INetworkPrefabInstanceHandler
    {
        public GameObject Prefab => prefab;
        private GameObject prefab;
        private int prewarmSize;
        private readonly Queue<NetworkObject> pooledObjects = new Queue<NetworkObject>();
        private bool isInitialized = false;

        /// <summary>
        /// Hàm khởi tạo thủ công thay vì dùng Awake để tránh lỗi Null Prefab
        /// </summary>
        public void Initialize(GameObject poolPrefab, int size = 10)
        {
            if (isInitialized) return;

            prefab = poolPrefab;
            prewarmSize = size;

            // 1. Pre-warm Pool
            for (int i = 0; i < prewarmSize; i++)
            {
                CreateNewInstanceToPool();
            }

            // 2. Đăng ký Handler trực tiếp với NGO
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.PrefabHandler != null)
            {
                NetworkManager.Singleton.PrefabHandler.AddHandler(prefab, this);
            }

            isInitialized = true;
        }

        private NetworkObject CreateNewInstanceToPool()
        {
            GameObject go = Instantiate(prefab, transform);
            go.SetActive(false);
            NetworkObject netObj = go.GetComponent<NetworkObject>();
            pooledObjects.Enqueue(netObj);
            return netObj;
        }

        private void OnDestroy()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.PrefabHandler != null && prefab != null)
            {
                NetworkManager.Singleton.PrefabHandler.RemoveHandler(prefab);
            }
        }

        #region INetworkPrefabInstanceHandler Implementation
        public NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation)
        {
            NetworkObject netObj;

            if (pooledObjects.Count > 0)
            {
                netObj = pooledObjects.Dequeue();
            }
            else
            {
                // Fallback tạo mới nếu pool thiếu
                netObj = CreateNewInstanceToPool();
                pooledObjects.Dequeue();
            }

            // Đặt vị trí trước khi Active
            netObj.transform.position = position;
            netObj.transform.rotation = rotation;
            netObj.gameObject.SetActive(true);

            return netObj;
        }

        public void Destroy(NetworkObject networkObject)
        {
            // Tắt GameObject trước, thu hồi về Pool
            networkObject.gameObject.SetActive(false);
            pooledObjects.Enqueue(networkObject);
        }
        #endregion
    }
}