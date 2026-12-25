using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.LocalObjectSpawner
{
    public class LocalObjectPool : MonoBehaviour
    {
        private LocalPoolableObject _prefab;
        private readonly Queue<LocalPoolableObject> _inactivePool = new Queue<LocalPoolableObject>();

        public void Initialize(GameObject prefab, int initialSize)
        {
            LocalPoolableObject poolablePrefab = prefab.GetComponent<LocalPoolableObject>();
            if (poolablePrefab == null)
            {
                Debug.LogError($"The prefab {prefab.name} does not have a LocalPoolableObject component.");
                return;
            }
            _prefab = poolablePrefab;

            StartCoroutine(CreateInstances(initialSize));
        }

        IEnumerator CreateInstances(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _inactivePool.Enqueue(CreateNewInstance());
                yield return null; // Wait for the next frame to avoid freezing
            }
        }

        // Chỉ tạo, không đưa vào hàng đợi: instance Get() giao đi mà vẫn nằm trong hàng đợi thì lần Get sau
        // trả lại chính nó dù đang được dùng (hoặc đã bị hủy theo đĩa) → NullReference làm hỏng cả trạm đang xử lý.
        private LocalPoolableObject CreateNewInstance()
        {
            LocalPoolableObject go = Instantiate(_prefab, transform);
            go.SetOwnerPool(this);
            go.gameObject.SetActive(false);
            return go;
        }

        public LocalPoolableObject Get(Vector3 position, Quaternion rotation)
        {
            LocalPoolableObject item = null;

            // Bỏ qua instance đã bị hủy từ bên ngoài
            while (item == null && _inactivePool.Count > 0) item = _inactivePool.Dequeue();
            if (item == null) item = CreateNewInstance();

            item.transform.position = position;
            item.transform.rotation = rotation;
            item.gameObject.SetActive(true);

            return item;
        }

        public void ReturnToPool(LocalPoolableObject item)
        {
            item.gameObject.SetActive(false);
            item.transform.SetParent(transform);
            _inactivePool.Enqueue(item);
        }
    }
}
