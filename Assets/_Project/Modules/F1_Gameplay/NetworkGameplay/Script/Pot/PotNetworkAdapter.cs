using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Feel;
using PanicKitchen.Holdable;
using PanicKitchen.Item;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class PotNetworkAdapter : NetworkBehaviour, IHoldable, ICarrier, IDropper
    {
        public DishSO MatchingRecipe => _matchingRecipe;
        public bool IsAllIngredientsCooked => _isAllIngredientCooked;
        public bool IsCarrying => _carryingItemsNet.Count > 0;
        public bool IsCooking => _isCooking;
        /// <summary>Món trong nồi đã cháy: không nấu tiếp, không ra đĩa, không thêm nguyên liệu — chỉ đổ thùng rác.</summary>
        public bool IsBurnt => IsAllInState(PreparationState.Burnt);
        public List<IngredientRequirement> IngredientsInPot => _carryingItemsLocal;
        [Header("References")]
        [SerializeField] private Pot _pot;
        [SerializeField] private PotCookLogic _potLogic;
        [SerializeField] private PotVisual _potVisual;
        [SerializeField] private PotDishDetector _potDishDectector;

        [Header("Pot Settings")]
        [SerializeField] private IngredientDatabaseSO _ingredientDatabase;
        [Tooltip("Loại dụng cụ: Pot (nồi) hay Pan (chảo). Chỉ nhận nguyên liệu có IngredientSO.cookware trùng loại.")]
        [SerializeField] private CookwareType _cookwareType = CookwareType.Pot;
        [Header("Debug")]
        [SerializeField] private List<IngredientRequirement> _carryingItemsDebug;
        [SerializeField] private int _maxCarry = 1;
        [SerializeField] private DishSO _matchingRecipe;
        [SerializeField] private bool _isAllIngredientCooked;

        private NetworkVariable<ProgressNet> _cookingProgress = new NetworkVariable<ProgressNet>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        
        private NetworkVariable<NetworkObjectReference> _carrierRef = new NetworkVariable<NetworkObjectReference>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private NetworkList<IngredientRequirementNet> _carryingItemsNet = new NetworkList<IngredientRequirementNet>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private ulong _networkId;
        [SerializeField] private List<IngredientRequirement> _carryingItemsLocal = new List<IngredientRequirement>();

        private bool _isCooking = false;

        void Awake()
        {
            _carryingItemsDebug.Clear();
            _maxCarry = 1;
            _matchingRecipe = null;
            _isAllIngredientCooked = false;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
        
            _networkId = NetworkObjectId;
            _carrierRef.OnValueChanged += HandleCarrierChanged;
            _carryingItemsNet.OnListChanged += HandleCarryingItemsChanged;
            _cookingProgress.OnValueChanged += HandleCookingStateChanged;
            _potLogic.OnCookCompleted += Server_HandleCookComplete;
            _potLogic.OnBurnt += Server_HandleBurnt;
            _potLogic.OnHeatChanged += _potVisual.SetHeat;

            PotManager.Instance.RegisterPot(this);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
        
            _carrierRef.OnValueChanged -= HandleCarrierChanged;
            _carryingItemsNet.OnListChanged -= HandleCarryingItemsChanged;
            _cookingProgress.OnValueChanged -= HandleCookingStateChanged;
            _potLogic.OnCookCompleted -= Server_HandleCookComplete;
            _potLogic.OnBurnt -= Server_HandleBurnt;
            _potLogic.OnHeatChanged -= _potVisual.SetHeat;
        }

        public void Init(LevelSO levelData)
        {
            _potVisual.Init(levelData);
            _potDishDectector.Init(levelData);
        }

        public void Server_StartCooking()
        {
            // Nồi rỗng hoặc không nằm trên bếp (vd bị nhấc/đổ trong lúc pause rồi resume) thì không nấu.
            if (!IsServer || _carryingItemsNet.Count == 0 || !IsOnStove()) return;

            // Đã cháy thì đặt lại lên bếp cũng không nấu nữa
            if(!_cookingProgress.Value.IsStarted && !IsBurnt)
            {
                double cookTime = _potLogic.GetCookTime(_carryingItemsLocal);

                _cookingProgress.Value = new ProgressNet
                {
                    IsStarted = true,
                    StartTime = NetworkManager.ServerTime.Time,
                    TotalTime = cookTime,
                    Progress = _cookingProgress.Value.Progress
                };
            }
        }

        public void Server_StopCooking()
        {
            if (IsServer && _cookingProgress.Value.IsStarted)
            {
                // Cộng dồn thời gian đã chạy trước khi pause
                float newProgress = CurrentServerProgress();
                
                _cookingProgress.Value = new ProgressNet
                {
                    IsStarted = false,
                    StartTime = NetworkManager.ServerTime.Time,
                    TotalTime = _cookingProgress.Value.TotalTime,
                    Progress = newProgress
                };

                // Nhấc nồi đúng lúc chuyển chín/cháy: đồng hồ dừng trước khi coroutine kịp báo → tự chốt trạng thái ở đây.
                ApplyCookState(newProgress, _cookingProgress.Value.TotalTime);
            }
        }

        private float CurrentServerProgress()
        {
            ProgressNet cooking = _cookingProgress.Value;
            if (!cooking.IsStarted || cooking.TotalTime <= 0) return cooking.Progress;
            return cooking.Progress + Mathf.Max(0f, (float)((NetworkManager.ServerTime.Time - cooking.StartTime) / cooking.TotalTime));
        }

        /// <summary>Server: chốt trạng thái chín/cháy theo đồng hồ nấu ngay lúc này (không chờ coroutine của frame sau).</summary>
        public void Server_SyncCookState()
        {
            if (!IsServer || !_cookingProgress.Value.IsStarted) return;
            float progress = CurrentServerProgress();
            if (_potLogic.IsBurntAt(progress, _cookingProgress.Value.TotalTime)) Server_StopCooking(); // cháy: dừng nấu + chốt cháy
            else ApplyCookState(progress, _cookingProgress.Value.TotalTime);
        }

        private void ApplyCookState(float progress, double totalTime)
        {
            if (_potLogic.IsBurntAt(progress, totalTime)) SetAllIngredients(PreparationState.Burnt);
            else if (progress >= 1f) SetAllIngredients(PreparationState.Cooked);
        }

        private void SetAllIngredients(PreparationState state)
        {
            for (int i = 0; i < _carryingItemsNet.Count; i++)
            {
                var item = _carryingItemsNet[i];
                // Đã cháy thì không quay lại "chín"; trùng trạng thái thì khỏi ghi (mỗi lần ghi là một event cho mọi máy)
                if (item.requiredState == state || item.requiredState == PreparationState.Burnt) continue;
                item.requiredState = state;
                _carryingItemsNet[i] = item;
            }
        }

        private bool IsOnStove() =>
            _carrierRef.Value.TryGet(out NetworkObject carrier) && carrier.GetComponentInChildren<StoveStationNetworkAdapter>() != null;

        private void HandleCarrierChanged(NetworkObjectReference previousCarrier, NetworkObjectReference newCarrier)
        {
            GameFeelEvents.Raise(newCarrier.Equals(default) ? FeelEvent.PutDown : FeelEvent.PickUp, transform.position);

            //Nếu newCarrier khác null, -> vật phẩm được nhặt
            ApplyCarriedPhysics(!newCarrier.Equals(default));
        }

        // Nhặt: tắt physics và collider. Thả: bật lại.
        // Server gọi thêm trực tiếp khi nhặt/thả, vì ghi cùng giá trị _carrierRef sẽ không kích hoạt OnValueChanged.
        private void ApplyCarriedPhysics(bool carried)
        {
            _pot.Rigidbody.isKinematic = carried;
            _pot.Collider.enabled = !carried;
        }

        private void HandleCarryingItemsChanged(NetworkListEvent<IngredientRequirementNet> changeEvent)
        {
            // Nguyên liệu bỏ vào nồi bị despawn ngay nên không có PutDown riêng → phát ở đây
            if (changeEvent.Type == NetworkListEvent<IngredientRequirementNet>.EventType.Add)
                GameFeelEvents.Raise(FeelEvent.PutDown, transform.position);

            // Chuyển từ list id sang list đối tượng
            _carryingItemsLocal.Clear();
            foreach (var item in _carryingItemsNet)
            {
                IngredientSO so = _ingredientDatabase.GetSOById(item.ingredientId.ToString());
                _carryingItemsLocal.Add(new IngredientRequirement { ingredient = so, requiredState = item.requiredState });
            }
            
            #if UNITY_EDITOR
            _carryingItemsDebug = _carryingItemsLocal;
            #endif

            //Đưa list để lấy công thức khớp
            _potDishDectector.UpdateIngredientList(_carryingItemsLocal);

            //Nếu có công thức khớp -> hiển thị UI theo công thức đó
            //Nếu không có công thức khớp -> hiển thị UI theo công thức có số lượng nguyên liệu cooked nhiều nhất
            _matchingRecipe = _potDishDectector.MatchingRecipe;
            
            if(_matchingRecipe == null)
            {
                // Level không có món nào cần nấu (vd tutorial) thì MaxCookedCountRecipe null: giữ _maxCarry cũ, UI chịu được recipe null.
                DishSO fallback = _potDishDectector.MaxCookedCountRecipe;
                if (fallback != null) _maxCarry = fallback.GetCookedIngredientCount();
                _potVisual.UpdateDishVisualLocally(fallback, _carryingItemsLocal);
            }
            else
            {
                _maxCarry = _matchingRecipe.GetCookedIngredientCount();
                _potVisual.UpdateDishVisualLocally(_matchingRecipe, _carryingItemsLocal);
            }

            //Nếu công thức khớp và tất cả nguyên liệu đều ở trạng thái Cooked -> nấu xong
            //Phải tính lại mỗi lần (đổ bỏ / thêm nguyên liệu / cháy) để không giữ cờ "chín" cũ
            bool isCookedNow = _matchingRecipe != null && _potDishDectector.IsAllIngredientsCooked;
            if (isCookedNow && !_isAllIngredientCooked) GameFeelEvents.Raise(FeelEvent.CookDone, transform.position, GetInstanceID());
            _isAllIngredientCooked = isCookedNow;
        }

        private void HandleCookingStateChanged(ProgressNet previousValue, ProgressNet newValue)
        {
            _isCooking = newValue.IsStarted;
            _potVisual.SetCooking(_isCooking);
            GameFeelEvents.Raise(_isCooking ? FeelEvent.CookStart : FeelEvent.CookStop, transform.position, GetInstanceID());

            if (_isCooking)
            {
                _potLogic.StartCooking(_carryingItemsLocal, newValue.StartTime, newValue.TotalTime, newValue.Progress);
            }
            else
            {
                _potLogic.StopCooking(newValue.StartTime, newValue.Progress);
            }
        }

        private void Server_HandleCookComplete()
        {
            if(!IsServer) return;

            SetAllIngredients(PreparationState.Cooked);
        }

        private void Server_HandleBurnt()
        {
            if(!IsServer) return;

            SetAllIngredients(PreparationState.Burnt);

            // Tắt lửa + tiếng xèo; giữ nguyên progress để biết đã cháy
            Server_StopCooking();
        }

        private bool IsAllInState(PreparationState state)
        {
            if (_carryingItemsLocal.Count == 0) return false;
            foreach (var item in _carryingItemsLocal)
            {
                if (item.requiredState != state) return false;
            }
            return true;
        }

        #region IHoldable implementation
        public bool IsPickedUp => !_carrierRef.Value.Equals(default);

        public Transform GetTransform()
        {
            return transform;
        }

        public void Server_OnDropped()
        {
            _carrierRef.Value = default;
            ApplyCarriedPhysics(false);
        }

        public void Server_OnPickedUp(ICarrier newCarrier)
        {
            ulong carrierId = newCarrier.NetworkId;
            if(NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(carrierId, out NetworkObject netObj))
            {
                _carrierRef.Value = new NetworkObjectReference(netObj);
                ApplyCarriedPhysics(true);
                return;
            }
            Debug.LogError($"Cannot find NetworkObject for carrierId {carrierId}. Pickup failed.");
        }
        #endregion


        #region ICarrier Implementation
        public ulong NetworkId => _networkId;
        public IHoldable CarryingItem => null;  //Không dùng tới
        public Transform Transform => transform;
        
        public bool CanCarry(IHoldable holdable)
        {
            Server_SyncCookState(); // món vừa cháy trong frame này thì không nhận thêm nguyên liệu

            //Nếu holdable không phải là nguyên liệu -> không thể đặt vào nồi
            IngredientNetworkAdapter ingredientAdapter = holdable?.GetTransform().GetComponent<IngredientNetworkAdapter>();
            if(ingredientAdapter == null) return false;

            //Nếu là loại nguyên liệu ko thể nấu -> không thể đặt vào nồi
            IngredientSO ingredientData = ingredientAdapter.IngredientData;
            PreparationState ingredientState = ingredientAdapter.IngredientState;
            if(!ingredientData.canBeCooked) return false;

            //Sai loại dụng cụ (thịt vào nồi, cơm vào chảo) -> không đặt được
            if(ingredientData.cookware != _cookwareType) return false;

            //Nếu nguyên liệu vừa có thể thái vừa có thể nấu -> phải được thái trước khi nấu
            if(ingredientData.canBeChopped && ingredientData.canBeCooked && ingredientState != PreparationState.Chopped) return false;
            
            //Món đã cháy -> phải đổ bỏ trước
            if(IsBurnt) return false;

            //Nếu đạt số lượng tối đa nồi có thể đựng -> không thể đặt thêm nguyên liệu
            if(_carryingItemsNet.Count >= _maxCarry) return false;

            return true;
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //Lấy thông tin nguyên liệu từ holdable
            IngredientNetworkAdapter ingredientAdapter = holdable.GetTransform().GetComponent<IngredientNetworkAdapter>();
            if(ingredientAdapter == null)
            {
                Debug.LogError("Holdable is not an IngredientNetworkAdapter. Cannot carry.");
                return;
            }
            IngredientSO ingredientData = ingredientAdapter?.IngredientData;
            PreparationState ingredientState = ingredientAdapter.IngredientState;

            //Cập nhật lại danh sách nguyên liệu đang được mang theo
            _carryingItemsNet.Add(new IngredientRequirementNet { ingredientId = ingredientData.IngredientId, requiredState = ingredientState });

            //Thêm nguyên liệu thì thời gian nấu giảm 1 nửa
            ProgressNet progress = _cookingProgress.Value;
            double currentTime = NetworkManager.ServerTime.Time;

            float currentProgress = progress.Progress;

            if (progress.IsStarted && progress.TotalTime > 0)
            {
                currentProgress += Mathf.Max(0f,
                    (float)((currentTime - progress.StartTime) / progress.TotalTime));
            }

            // Progress có thể > 1 (đang để quá lửa) -> chặn ở 1 rồi mới chia đôi, đồng hồ cháy reset theo
            currentProgress = Mathf.Min(currentProgress, 1f) * 0.5f;

            _cookingProgress.Value = new ProgressNet
            {
                IsStarted = progress.IsStarted,
                StartTime = currentTime,
                TotalTime = progress.TotalTime,
                Progress = currentProgress
            };

            //Xóa nguyên liệu khỏi scene
            NetworkItemSpawner.Instance.Server_DespawnItem(holdable.GetTransform().gameObject);
        }

        public Transform GetHoldPoint()
        {
            Debug.LogWarning("PlateNetworkAdapter does not support GetHoldPoint. Use Server_DropSpecificItem instead.");
            return null;
        }
        #endregion

        #region IDropper Implementation
        public bool CanDropItem => false;    //Có thể bỏ món khi tương tác với thùng rác
        public IHoldable ItemToDrop => null;

        public void Server_DropItem()
        {
            _carryingItemsNet.Clear();
            _cookingProgress.Value = new ProgressNet();
            _maxCarry = 1;
        }
        #endregion
    }
}