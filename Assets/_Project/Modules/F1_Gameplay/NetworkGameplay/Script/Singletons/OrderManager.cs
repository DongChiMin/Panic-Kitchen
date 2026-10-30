using UnityEngine;
using PanicKitchen.Item;
using System.Collections.Generic;
using System.Collections;
using System;
using Unity.Netcode;
using Unity.Collections;

namespace PanicKitchen.Network.Gameplay
{
    public class OrderManager : NetworkBehaviour
    {
        public static OrderManager Instance { get; private set; }

        public event Action <DishSO> OnCorrectOrderDelivered;
        public event Action OnWrongOrderDelivered;
        public event Action<DishSO> OnOrderSpawned;

        /// <summary>Số đơn đã giao đúng trong lượt chơi này (server authority, dùng cho panel tổng kết).</summary>
        public int CompletedOrderCount => _completedOrders != null ? _completedOrders.Count : 0;
        /// <summary>Số đơn sinh ra mà chưa kịp giao khi hết giờ (dùng cho panel tổng kết).</summary>
        public int MissedOrderCount => _currentOrders != null ? _currentOrders.Count : 0;

        [SerializeField] private DishDatabaseSO _dishDatabase;
        [SerializeField] private LevelSO _levelData;
        [SerializeField] private float _spawnInterval = 5f;
        private List<DishSO> _activeOrders;     //Danh sách món có thể xuất hiện
        private int _maxConcurrentOrders;       //Số lượng đơn tối đa có thể xuất hiện cùng lúc
        private List<DishSO> _currentOrders;        //Danh sách món đang chờ phục vụ
        private List<DishSO> _completedOrders;      //Danh sách món đã hoàn thành

        private NetworkList<FixedString32Bytes> _currentOrdersNet = new NetworkList<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);



        public override void OnNetworkSpawn()
        {
            // DeliveryCounter spawn động từ LevelLoader nên có thể đến sau manager này.
            if (DeliveryCounterNetworkAdapter.Instance != null)
                DeliveryCounterNetworkAdapter.Instance.OnPlateDelivered += HandlePlateDelivered;
            else
                DeliveryCounterNetworkAdapter.OnInstanceSpawned += HandleDeliveryCounterSpawned;

            _currentOrdersNet.OnListChanged += HandleCurrentOrdersNetChanged;

            StartCoroutine(RefreshLateJoiner());

            if(IsServer) StartSpawn();
        }

        public override void OnNetworkDespawn()
        {
            if (DeliveryCounterNetworkAdapter.Instance != null)
                DeliveryCounterNetworkAdapter.Instance.OnPlateDelivered -= HandlePlateDelivered;
            DeliveryCounterNetworkAdapter.OnInstanceSpawned -= HandleDeliveryCounterSpawned;
            _currentOrdersNet.OnListChanged -= HandleCurrentOrdersNetChanged;
        }

        private void HandleDeliveryCounterSpawned(DeliveryCounterNetworkAdapter counter)
        {
            counter.OnPlateDelivered += HandlePlateDelivered;
        }

        private void Awake()
        {
            if(Instance != null && Instance != this)
            {
                Destroy(this.gameObject);
            }
            else
            {
                Instance = this;
            }

            _levelData = GameplayLevelSelection.Resolve(_levelData);
            _activeOrders = _levelData.availableRecipes;
            _maxConcurrentOrders = _levelData.MaxConcurrentOrders;
            _completedOrders = new List<DishSO>();
            _currentOrders = new List<DishSO>();
        }

        private void StartSpawn()
        {
            StartCoroutine(SpawnOrders(_activeOrders, _maxConcurrentOrders));
        }

        IEnumerator SpawnOrders(List<DishSO> activeOrders, int maxConcurrentOrders)
        {
            yield return new WaitForSeconds(1f); // Delay before starting the spawn loop
            while (true)
            {
                //Nếu chưa đạt max số lượng đơn thì mới spawn
                if (_currentOrders.Count < maxConcurrentOrders)
                {
                    DishSO newOrder = activeOrders[UnityEngine.Random.Range(0, activeOrders.Count)];
                    _currentOrdersNet.Add(newOrder.DishID);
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
                _currentOrdersNet.Remove(deliveredDish.DishID);
                DeliverCorrectOrderClientRPC(deliveredDish.DishID);
            }
            else
            {
                DeliverWrongOrderClientRPC();
            }
        }

        [ClientRpc]
        private void DeliverCorrectOrderClientRPC(FixedString32Bytes deliveredDishId)
        {
            DishSO deliveredDish = _dishDatabase.GetDishById(deliveredDishId.ToString());
            OnCorrectOrderDelivered?.Invoke(deliveredDish);
            
            //TODO: xử lý effect khi người chơi giao đúng món ăn
            
        }

        [ClientRpc]
        private void DeliverWrongOrderClientRPC()
        {
            // TODO: xử lý effect khi người chơi giao sai món ăn
            OnWrongOrderDelivered?.Invoke();
        }

        private void HandleCurrentOrdersNetChanged(NetworkListEvent<FixedString32Bytes> changeEvent)
        {
            switch (changeEvent.Type)
            {
                case NetworkListEvent<FixedString32Bytes>.EventType.Add:
                    DishSO newOrder = _dishDatabase.GetDishById(changeEvent.Value.ToString());
                    if (newOrder != null)
                    {
                        _currentOrders.Add(newOrder);
                        OnOrderSpawned?.Invoke(newOrder);
                    }
                    else
                    {
                        Debug.LogWarning($"Dish with ID {changeEvent.Value} not found in the database.");
                    }
                    break;
                case NetworkListEvent<FixedString32Bytes>.EventType.Remove:
                    DishSO removedOrder = _dishDatabase.GetDishById(changeEvent.Value.ToString());
                    if (removedOrder != null)
                    {
                        _currentOrders.Remove(removedOrder);
                        _completedOrders.Add(removedOrder);
                    }
                    else
                    {
                        Debug.LogWarning($"Dish with ID {changeEvent.Value} not found in the database.");
                    }
                    break;
                default:
                    break;
            }
        }

        // Đồng bộ dữ liệu hiện tại cho người chơi vào sau (Late-joiner)
        IEnumerator RefreshLateJoiner()
        {
            //Đồng bộ danh sách order đang yêu cầu
            foreach (var dishIdBytes in _currentOrdersNet)
            {
                DishSO existingDish = _dishDatabase.GetDishById(dishIdBytes.ToString());
                if (existingDish != null)
                {
                    _currentOrders.Add(existingDish);
                    // Gọi sự kiện để UI của người chơi mới spawn ra các đơn đang có sẵn
                    OnOrderSpawned?.Invoke(existingDish);
                }

                yield return null;
            }
        }
    }
}

