using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Item;
using UnityEngine;

namespace PanicKitchen.Gameplay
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
                CreateNewInstance();
                yield return null; // Wait for the next frame to avoid freezing
            }
        }

        private LocalPoolableObject CreateNewInstance()
        {
            LocalPoolableObject go = Instantiate(_prefab, transform);
            go.SetOwnerPool(this);
            go.gameObject.SetActive(false);

            _inactivePool.Enqueue(go);
            return go;
        }

        public LocalPoolableObject Get(Vector3 position, Quaternion rotation)
        {
            LocalPoolableObject item;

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
