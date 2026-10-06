using PanicKitchen.Core;
using UnityEngine;
using PanicKitchen.Item;
using System.Collections.Generic;
using System.Collections;
using System;
using PanicKitchen.Network.Gameplay;

namespace PanicKitchen.Gameplay
{
    public class OrderController : Singleton<OrderController>
    {
        public event Action <DishSO> OnCorrectOrderDelivered;
        public event Action OnWrongOrderDelivered;
        public event Action<DishSO> OnOrderSpawned;

        [SerializeField] private LevelSO _levelData;
        [SerializeField] private float _spawnInterval = 5f;
        private List<DishSO> _activeOrders;
        private int _maxConcurrentOrders;
        private List<DishSO> _currentOrders;

        void OnEnable()
        {
            DeliveryCounterNetworkAdapter.Instance.OnPlateDelivered += HandlePlateDelivered;
        }

        void OnDisable()
        {
            DeliveryCounterNetworkAdapter.Instance.OnPlateDelivered -= HandlePlateDelivered;
        }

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

        private void HandlePlateDelivered(PlateNetworkAdapter plateNet)
        {
            DishSO deliveredDish = plateNet.MatchingRecipe;
            List<IngredientRequirement> deliveredIngredients = plateNet.CarryingItems;

            //Người chơi giao đúng món ăn
            if (deliveredDish != null && deliveredDish.IsContainAll(deliveredIngredients) && _currentOrders.Contains(deliveredDish))
            {
                _currentOrders.Remove(deliveredDish);
                OnCorrectOrderDelivered?.Invoke(deliveredDish);
                //TODO: xử lý effect khi người chơi giao đúng món ăn
            }
            else
            {
                // TODO: xử lý effect khi người chơi giao sai món ăn
                OnWrongOrderDelivered?.Invoke();
            }
        }
    }
}

