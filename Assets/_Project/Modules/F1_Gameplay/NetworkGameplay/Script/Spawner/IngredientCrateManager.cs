using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Item;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class IngredientCrateManager : MonoBehaviour
    {
        [SerializeField] private int defaultPoolSize = 10;

        [Header("Debug")]
        [SerializeField] private List<NetworkObjectPool> _pools = new List<NetworkObjectPool>();
        IngredientCrate[] crates;

        void Awake()
        {
            InitializePools();
        }

        private void InitializePools()
        {
            crates = FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None);
            HashSet<GameObject> prefabsToPool = new HashSet<GameObject>();

            // Lọc danh sách các Prefab độc bản (tránh tạo Pool trùng lặp)
            foreach (var crate in crates)
            {
                if (crate.IngredientData != null && crate.IngredientData.rawPrefab != null)
                {
                    prefabsToPool.Add(crate.IngredientData.rawPrefab);

                    // Thu thập thêm dạng đã thái / đã cooked nếu cần
                    if (crate.IngredientData.choppedPrefab != null) 
                        prefabsToPool.Add(crate.IngredientData.choppedPrefab);

                    //TODO: Nếu có thêm dạng đã nấu chín, thêm vào đây
                }
                else
                {
                    Debug.LogWarning($"IngredientCrate '{crate.name}' does not have a valid IngredientData or rawPrefab assigned. Please check the configuration.");
                }
            }

            // Tiến hành tự tạo GameObject con + AddComponent runtime
            _pools.Clear();
            foreach (GameObject prefab in prefabsToPool)
            {
                // 1. Tạo GameObject con đặt tên theo Prefab
                GameObject poolGO = new GameObject($"Pool_{prefab.name}");
                poolGO.transform.SetParent(transform);

                // 2. AddComponent
                NetworkObjectPool poolComponent = poolGO.AddComponent<NetworkObjectPool>();

                // 3. Gọi hàm Initialize truyền Prefab vào
                poolComponent.Initialize(prefab, defaultPoolSize);
                _pools.Add(poolComponent);
            }
        }

        void OnEnable()
        {
            foreach (var crate in crates)
            {
                crate.ItemRequested += OnItemRequested;
            }
        }

        void OnDisable()
        {
            foreach (var crate in crates)
            {
                crate.ItemRequested -= OnItemRequested;
            }
        }

        private void OnItemRequested(IngredientCrate crate)
        {
            IngredientSO ingredientData = crate.IngredientData;
            if (ingredientData == null || ingredientData.rawPrefab == null)
            {
                Debug.LogWarning($"IngredientCrate '{crate.name}' does not have a valid IngredientData or rawPrefab assigned. Cannot spawn item.");
                return;
            }
            // Tìm NetworkObjectPool tương ứng với Prefab
            NetworkObjectPool pool = FindPoolForPrefab(ingredientData.rawPrefab);
            if (pool != null)
            {
                NetworkObject netObj = pool.Instantiate(0, crate.GetHoldPoint().position, crate.GetHoldPoint().rotation);
                netObj.Spawn();
                crate.CarryItem(netObj.GetComponent<IHoldable>());
            }
            else
            {
                Debug.LogWarning($"No NetworkObjectPool found for prefab '{ingredientData.rawPrefab.name}'. Please ensure the pool is initialized correctly.");
            }
        }

        private NetworkObjectPool FindPoolForPrefab(GameObject prefab)
        {
            foreach (var pool in _pools)
            {
                if (pool != null && pool.Prefab == prefab)
                {
                    return pool;
                }
            }
            return null;
        }
    }
}