// Thuộc Assembly: PanicKitchen.Network.Gameplay
using Unity.Netcode;
using UnityEngine;
using PanicKitchen.Core;

namespace PanicKitchen.Network.Gameplay
{
    using System.Collections.Generic;
    using Unity.Netcode;
    using UnityEngine;

    public class NetworkObjectPool : MonoBehaviour, INetworkPrefabInstanceHandler
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private int prewarmSize = 10;
        private Queue<NetworkObject> pooledObjects = new Queue<NetworkObject>();

        private void Awake()
        {
            // Tạo trước các đối tượng (Pre-warm)
            for (int i = 0; i < prewarmSize; i++)
            {
                GameObject go = Instantiate(prefab, transform);
                go.SetActive(false);
                pooledObjects.Enqueue(go.GetComponent<NetworkObject>());
            }
        }

        private void Start()
        {
            // Đăng ký handler với NGO NetworkManager
            NetworkManager.Singleton.PrefabHandler.AddHandler(prefab, this);
        }

        private void OnDestroy()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.PrefabHandler.RemoveHandler(prefab);
            }
        }

        // NGO tự gọi hàm này trên Client khi có lệnh Spawn từ Server
        public NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation)
        {
            NetworkObject netObj;
            if (pooledObjects.Count > 0)
            {
                netObj = pooledObjects.Dequeue();
                netObj.transform.position = position;
                netObj.transform.rotation = rotation;
                netObj.gameObject.SetActive(true);
            }
            else
            {
                // Fallback nếu pool cạn kiệt đột xuất
                GameObject go = Instantiate(prefab, position, rotation);
                netObj = go.GetComponent<NetworkObject>();
            }
            return netObj;
        }

        // NGO tự gọi hàm này khi gọi Despawn để thu hồi object về pool
        public void Destroy(NetworkObject networkObject)
        {
            networkObject.gameObject.SetActive(false);
            networkObject.transform.SetParent(transform); // Đặt lại parent để giữ gọn trong hierarchy
            pooledObjects.Enqueue(networkObject);
        }
    }
}