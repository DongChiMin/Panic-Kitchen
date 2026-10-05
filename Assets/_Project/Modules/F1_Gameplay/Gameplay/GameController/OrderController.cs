using PanicKitchen.Core;
using UnityEngine;
using PanicKitchen.Item;
using System.Collections.Generic;
using System.Collections;
using System;

namespace PanicKitchen.Gameplay
{
    public class OrderController : Singleton<OrderController>
    {
        public event Action<DishSO> OnOrderSpawned;
        public event Action<DishSO> OnOrderDespawned;

        [SerializeField] private LevelSO _levelData;
        [SerializeField] private float _spawnInterval = 5f;
        private List<DishSO> _activeOrders;
        private int _maxConcurrentOrders;
        private List<DishSO> _currentOrders;

        protected override void Awake()
        {
            base.Awake();
            _activeOrders = _levelData.availableRecipes;
            _maxConcurrentOrders = _levelData.MaxConcurrentOrders;
            _currentOrders = new List<DishSO>();
        }

        void Start()
        {
            StartCoroutine(SpawnOrders(_activeOrders, _maxConcurrentOrders));
        }

        IEnumerator SpawnOrders(List<DishSO> activeOrders, int maxConcurrentOrders)
        {
            while (true)
            {
                //Nếu chưa đạt max số lượng đơn thì mới spawn
                if (_currentOrders.Count < maxConcurrentOrders)
                {
                    DishSO newOrder = activeOrders[UnityEngine.Random.Range(0, activeOrders.Count)];
                    _currentOrders.Add(newOrder);
                    OnOrderSpawned?.Invoke(newOrder);
                }
                yield return new WaitForSeconds(_spawnInterval); // Adjust the spawn interval as needed
            }
        }
    }
}

