using UnityEngine;
using PanicKitchen.Item;
using System.Collections.Generic;
using System.Collections;
using System;
using System.Linq;
using Unity.Netcode;
using Unity.Collections;

namespace PanicKitchen.Network.Gameplay
{
    public class OrderManager : NetworkBehaviour
    {
        public static OrderManager Instance { get; private set; }

        /// <summary>Tutorial: true = chưa ra đơn mới (server). Đặt trước khi đơn đầu tiên xuất hiện.</summary>
        public static bool TutorialHoldSpawning;
        /// <summary>Tutorial: true = đơn đang chờ không bị trừ thời gian nên không hết hạn trong lúc học (server).</summary>
        public static bool TutorialHoldExpiry;

        /// <summary>Tutorial: món của đơn kế tiếp (một lần) thay vì chọn ngẫu nhiên. Dùng cho đơn đầu tiên (cà chua).</summary>
        public static DishSO TutorialNextOrder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTutorialHolds()
        {
            TutorialHoldSpawning = false;
            TutorialHoldExpiry = false;
            TutorialNextOrder = null;
        }

        public event Action <DishSO> OnCorrectOrderDelivered;
        public event Action OnWrongOrderDelivered;
        public event Action<DishSO> OnOrderSpawned;
        /// <summary>Đơn hết thời gian mà chưa được giao (đã bị gỡ khỏi danh sách chờ).</summary>
        public event Action<DishSO> OnOrderExpired;

        /// <summary>Số đơn bị hết thời gian trong lượt chơi này (dùng cho panel tổng kết).</summary>
        public int ExpiredOrderCount { get; private set; }
        /// <summary>Tổng điểm thực bị trừ vì đơn hết thời gian (chỉ server).</summary>
        public int ExpiredPenaltyTotal { get; private set; }
        /// <summary>Số lần giao sai món trong lượt chơi này (chỉ server).</summary>
        public int WrongOrderCount { get; private set; }
        /// <summary>Tổng điểm thực bị trừ vì giao sai món (chỉ server).</summary>
        public int WrongPenaltyTotal { get; private set; }

        /// <summary>Số đơn đã giao đúng trong lượt chơi này (server authority, dùng cho panel tổng kết).</summary>
        public int CompletedOrderCount => _completedOrders != null ? _completedOrders.Count : 0;
        /// <summary>Tổng BaseScore của các món đã giao đúng (server).</summary>
        public int CompletedOrderScore => _completedOrders != null ? _completedOrders.Sum(d => d.BaseScore) : 0;

        [SerializeField] private DishDatabaseSO _dishDatabase;
        [SerializeField] private LevelSO _levelData;
        [SerializeField] private float _spawnInterval = 5f;
        [Tooltip("Số đơn tối thiểu luôn có trên màn: thiếu là ra đơn mới ngay, không chờ nhịp _spawnInterval " +
                 "(không vượt MaxConcurrentOrders của level).")]
        [SerializeField] private int _minOrdersOnScreen = 2;
        [Tooltip("Điểm bị trừ mỗi khi một đơn hết thời gian (điểm không xuống dưới 0).")]
        [SerializeField, Min(0)] private int _expiredOrderPenalty = 10;
        [Tooltip("Điểm bị trừ mỗi lần giao sai món (điểm không xuống dưới 0).")]
        [SerializeField, Min(0)] private int _wrongOrderPenalty = 10;
        private bool _spawningStarted;
        private List<DishSO> _activeOrders;     //Danh sách món có thể xuất hiện
        private int _maxConcurrentOrders;       //Số lượng đơn tối đa có thể xuất hiện cùng lúc
        private List<DishSO> _currentOrders;        //Danh sách món đang chờ phục vụ
        private List<DishSO> _completedOrders;      //Danh sách món đã hoàn thành

        private class PendingOrder
        {
            public DishSO Dish;
            public float RemainingTime;
        }
        private readonly List<PendingOrder> _pendingOrders = new List<PendingOrder>();     //Chỉ server dùng: đếm ngược thời gian từng đơn (theo thứ tự spawn)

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

        private void Update()
        {
            if (!IsServer || !IsSpawned) return;
            // Hết giờ là chốt điểm: đơn còn lại không tính là missed, không trừ thêm sau khi đã công bố kết quả.
            if (LevelEndController.HasLevelEnded) return;

            for (int i = _pendingOrders.Count - 1; i >= 0; i--)
            {
                PendingOrder pending = _pendingOrders[i];
                if (!TutorialHoldExpiry) pending.RemainingTime -= Time.deltaTime;
                if (pending.RemainingTime > 0f) continue;

                _pendingOrders.RemoveAt(i);
                _currentOrdersNet.Remove(pending.Dish.DishID);
                ExpiredOrderCount++;
                if (ScoreManager.Instance != null) ExpiredPenaltyTotal += ScoreManager.Instance.Server_ApplyPenalty(_expiredOrderPenalty);
                ExpireOrderClientRPC(pending.Dish.DishID);
            }

            TopUpOrders();
        }

        /// <summary>Server: giữ ít nhất <see cref="_minOrdersOnScreen"/> đơn trong lúc đang chơi (giao/hết hạn là bù ngay).</summary>
        private void TopUpOrders()
        {
            // Chưa bắt đầu ra đơn / intro hoặc tạm dừng (timeScale = 0) / đã hết giờ thì không bù.
            if (!_spawningStarted || TutorialHoldSpawning || LevelEndController.HasLevelEnded || Time.timeScale <= 0f) return;
            if (_activeOrders == null || _activeOrders.Count == 0) return;

            int minimum = Mathf.Min(_minOrdersOnScreen, Mathf.Max(1, _maxConcurrentOrders));
            while (_pendingOrders.Count < minimum) SpawnRandomOrder();
        }

        private void SpawnRandomOrder()
        {
            DishSO order = TutorialNextOrder != null ? TutorialNextOrder : _activeOrders[UnityEngine.Random.Range(0, _activeOrders.Count)];
            TutorialNextOrder = null;
            _currentOrdersNet.Add(order.DishID);
            _pendingOrders.Add(new PendingOrder { Dish = order, RemainingTime = order.OrderTimeLimit });
        }

        private void StartSpawn()
        {
            StartCoroutine(SpawnOrders(_activeOrders, _maxConcurrentOrders));
        }

        IEnumerator SpawnOrders(List<DishSO> activeOrders, int maxConcurrentOrders)
        {
            yield return new WaitForSeconds(1f); // Delay before starting the spawn loop
            _spawningStarted = true;
            while (true)
            {
                //Nếu chưa đạt max số lượng đơn thì mới spawn
                if (!TutorialHoldSpawning && _pendingOrders.Count < maxConcurrentOrders && activeOrders != null && activeOrders.Count > 0)
                    SpawnRandomOrder();
                yield return new WaitForSeconds(_spawnInterval); // Adjust the spawn interval as needed
            }
        }

        /// <summary>Sinh thêm một đơn ngay (server), bỏ qua giới hạn đơn tối đa. Dùng cho cheat/debug.</summary>
        public void Server_SpawnOrder()
        {
            if (!IsServer || !IsSpawned || _activeOrders == null || _activeOrders.Count == 0) return;
            SpawnRandomOrder();
        }

        /// <summary>Hoàn thành đơn cũ nhất ngay (server) như thể giao đúng món: gỡ đơn + cộng BaseScore. Dùng cho cheat/debug. Trả false nếu không có đơn.</summary>
        public bool Server_CompleteOldestOrder()
        {
            if (!IsServer || !IsSpawned || _pendingOrders.Count == 0) return false;
            DishSO dish = _pendingOrders[0].Dish;
            _pendingOrders.RemoveAt(0);
            _currentOrdersNet.Remove(dish.DishID);
            DeliverCorrectOrderClientRPC(dish.DishID);
            return true;
        }

        private void HandlePlateDelivered(PlateNetworkAdapter plateNet)
        {
            DishSO deliveredDish = plateNet.MatchingRecipe;
            List<IngredientRequirement> deliveredIngredients = plateNet.CarryingItems;

            // Đĩa khớp trọn một đơn đang chờ nhưng MatchingRecipe trỏ sang món khác (công thức lồng nhau) → dùng đơn đúng
            if (deliveredDish == null || !deliveredDish.IsContainAll(deliveredIngredients))
            {
                foreach (DishSO order in _currentOrders)
                {
                    if (order != null && order.IsContainAll(deliveredIngredients)) { deliveredDish = order; break; }
                }
            }

            //Người chơi giao đúng món ăn
            if (deliveredDish != null && deliveredDish.IsContainAll(deliveredIngredients) && _currentOrders.Contains(deliveredDish))
            {
                //Gỡ đơn cũ nhất khớp món (khớp với NetworkList.Remove và UI) khỏi bộ đếm thời gian
                int pendingIndex = _pendingOrders.FindIndex(p => p.Dish == deliveredDish);
                if (pendingIndex >= 0) _pendingOrders.RemoveAt(pendingIndex);

                _currentOrdersNet.Remove(deliveredDish.DishID);
                DeliverCorrectOrderClientRPC(deliveredDish.DishID);
            }
            else
            {
                // Hết giờ là đã chốt điểm, không phạt thêm.
                if (IsServer && !LevelEndController.HasLevelEnded)
                {
                    WrongOrderCount++;
                    if (ScoreManager.Instance != null) WrongPenaltyTotal += ScoreManager.Instance.Server_ApplyPenalty(_wrongOrderPenalty);
                }
                DeliverWrongOrderClientRPC();
            }
        }

        [ClientRpc]
        private void DeliverCorrectOrderClientRPC(FixedString32Bytes deliveredDishId)
        {
            DishSO deliveredDish = _dishDatabase.GetDishById(deliveredDishId.ToString());
            _completedOrders.Add(deliveredDish);
            OnCorrectOrderDelivered?.Invoke(deliveredDish);

            //TODO: xử lý effect khi người chơi giao đúng món ăn

        }

        [ClientRpc]
        private void ExpireOrderClientRPC(FixedString32Bytes expiredDishId)
        {
            DishSO expiredDish = _dishDatabase.GetDishById(expiredDishId.ToString());
            if (expiredDish == null) return;

            if (!IsServer) ExpiredOrderCount++;
            OnOrderExpired?.Invoke(expiredDish);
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

