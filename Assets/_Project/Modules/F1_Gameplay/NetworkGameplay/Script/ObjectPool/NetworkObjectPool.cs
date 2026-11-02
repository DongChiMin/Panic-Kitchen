// Thuộc Assembly: PanicKitchen.Network.Gameplay
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class NetworkObjectPool : MonoBehaviour
    {
        private GameObject _prefab;
        private readonly Queue<NetworkPoolableObject> _inactivePool = new Queue<NetworkPoolableObject>();

        public void Initialize(GameObject prefab, int initialSize)
        {
            _prefab = prefab;

            for (int i = 0; i < initialSize; i++)
            {
                _inactivePool.Enqueue(CreateNewInstance());
            }
        }

        // Chỉ tạo instance, không đưa vào hàng đợi: instance Get() giao đi mà vẫn nằm trong hàng đợi
        // thì lần Get sau sẽ trả lại chính nó dù đang được dùng (vật bị dịch chuyển / xếp chồng lại).
        private NetworkPoolableObject CreateNewInstance()
        {
            GameObject go = Instantiate(_prefab, transform);
            go.SetActive(false);

            NetworkPoolableObject poolable = go.GetComponent<NetworkPoolableObject>();
            if (poolable == null)
            {
                poolable = go.AddComponent<NetworkPoolableObject>();
            }

            return poolable;
        }

        public NetworkPoolableObject Get(Vector3 position, Quaternion rotation)
        {
            NetworkPoolableObject item;

            if (_inactivePool.Count > 0)
            {
                item = _inactivePool.Dequeue();
            }
            else
            {
                item = CreateNewInstance();
            }

            item.transform.position = position;
            item.transform.rotation = rotation;
            item.gameObject.SetActive(true);

            // Lắng nghe sự kiện để khi nào Despawn thì tự chui lại vào Queue
            item.OnDespawnToPool -= ReturnToPool;
            item.OnDespawnToPool += ReturnToPool;

            return item;
        }

        private void ReturnToPool(NetworkPoolableObject item)
        {
            item.OnDespawnToPool -= ReturnToPool;
            item.gameObject.SetActive(false);
            item.transform.SetParent(transform);
            _inactivePool.Enqueue(item);
        }
    }
}