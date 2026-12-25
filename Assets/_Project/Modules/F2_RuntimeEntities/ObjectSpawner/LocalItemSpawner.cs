using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.LocalObjectSpawner
{
    public class LocalItemSpawner : MonoBehaviour
    {
        public static LocalItemSpawner Instance { get; private set; }

        private readonly Dictionary<GameObject, LocalObjectPool> _pools = new Dictionary<GameObject, LocalObjectPool>();

        private void Awake()
        {
            if(Instance != null && Instance != this)
            {
                Destroy(this.gameObject);
                return;
            }
            Instance = this;
        }

        public void RegisterPrefab(GameObject prefab, int prewarmSize = 10)
        {
            StartCoroutine(RegisterPrefabDelay(prefab, prewarmSize));
        }
        
        IEnumerator RegisterPrefabDelay(GameObject prefab, int prewarmSize = 10)
        {
            yield return null;
            CreatePool(prefab, prewarmSize);
        }

        private void CreatePool(GameObject prefab, int prewarmSize)
        {
            if (prefab == null || _pools.ContainsKey(prefab)) return;

            GameObject obj = new GameObject();
            obj.transform.SetParent(transform);
            LocalObjectPool pool = obj.AddComponent<LocalObjectPool>();

            pool.name = $"Pool_{prefab.name}";
            pool.Initialize(prefab, prewarmSize);

            _pools.Add(prefab, pool);
        }

        public GameObject Local_SpawnItem(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (!_pools.ContainsKey(prefab))
            {
                CreatePool(prefab, 5); // Tự động đăng ký nếu chưa có (tạo ngay vì dùng liền ở dưới)
            }

            GameObject item = _pools[prefab].Get(position, rotation).gameObject;
            return item;
        }

        public void Local_DespawnItem(GameObject item)
        {
            LocalPoolableObject poolable = item.GetComponent<LocalPoolableObject>();
            if (poolable != null)
            {
                poolable.DespawnSelf();
            }
            else
            {
                Debug.LogWarning($"The item {item.name} does not have a LocalPoolableObject component. Destroying the object instead.");
                Destroy(item);
            }
        }
    }
}
