using System;
using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Feel;
using PanicKitchen.Holdable;
using PanicKitchen.Item;
using PanicKitchen.LocalObjectSpawner;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class PlateNetworkAdapter : NetworkBehaviour, IHoldable, ICarrier, IDropper
    {
        #region Properties and Fields
        public bool IsDirty => _isDirty.Value;
        public DishSO MatchingRecipe => _matchingRecipe;
        public List<IngredientRequirement> CarryingItems => _carryingItemsLocal;

        [Header("References")]
        [SerializeField] private Transform _holdPoint;
        [SerializeField] private IngredientDatabaseSO _ingredientDatabase;
        [SerializeField] private Plate _plate;
        [SerializeField] private IngredientCarrierUI _plateIngredientUI;

        [Header("Debug")]
        [SerializeField] private List<DishSO> _availableRecipes;
        [SerializeField] private Dish _dishVisual;
        private PlatedVisualSetSO _platedVisualSet;
        private Dish _dishVisualSource;
        [SerializeField] private List<IngredientRequirement> _carryingItemsLocal;
        
        private NetworkVariable<bool> _isDirty = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private NetworkList<IngredientRequirementNet> _carryingItemsNet;
        private NetworkVariable<NetworkObjectReference> _carrierRef = new NetworkVariable<NetworkObjectReference>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private ulong _networkId;
        private List<IngredientRequirement> _ingredientsTemp;
        private DishSO _matchingRecipe;


        #endregion


        #region Unity Methods
        void Awake()
        {
            _ingredientsTemp = new List<IngredientRequirement>();
            _availableRecipes = new List<DishSO>();
            _dishVisual = null;
            _carryingItemsNet = new NetworkList<IngredientRequirementNet>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
            _carryingItemsLocal = new List<IngredientRequirement>();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            // Nếu là Client: Tắt mô phỏng vật lý chủ động để không bị lệch với Server
            if (!IsServer)
            {
                _plate.Rigidbody.isKinematic = true;
            }

            _carrierRef.OnValueChanged += OnCarrierChanged;
            _isDirty.OnValueChanged += OnDirtyStateChanged;

            // Plate lấy lại từ pool có thể còn _carrierRef cũ (Server_OnPickedUp bị gọi sau khi đã despawn).
            // Reset để lần nhặt tiếp theo luôn đổi giá trị, rồi áp vật lý theo trạng thái hiện tại.
            if (IsServer && IsPickedUp)
            {
                _carrierRef.Value = default;
            }
            ApplyCarriedPhysics(IsPickedUp);

            PlateManager.Instance.RegisterPlate(this);

            //Xử lý nguyên liệu
            _carryingItemsNet.OnListChanged += OnCarryingItemsChanged;

            // Nếu Client vào muộn (Late-Join), tự render lại trạng thái hiện tại
            if (!IsServer)
            {
                UpdateDishVisualLocally();
            }

            // Giá trị dirty khởi tạo đến cùng lúc spawn nên OnValueChanged không nổ, áp visual thủ công
            if (_isDirty.Value)
            {
                _plate.SetDirty();
            }

            _networkId = NetworkObjectId;
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            _carrierRef.OnValueChanged -= OnCarrierChanged;
            _isDirty.OnValueChanged -= OnDirtyStateChanged;

            //Xử lý nguyên liệu
            _carryingItemsNet.OnListChanged -= OnCarryingItemsChanged;
        }

        public void Init(LevelSO levelData)
        {
            _availableRecipes = levelData.availableRecipes;
            _platedVisualSet = levelData.world != null ? levelData.world.platedVisualSet : null;
            _availableRecipes.Sort((a, b) => b.requiredIngredients.Count.CompareTo(a.requiredIngredients.Count)); // Sắp xếp công thức theo số lượng nguyên liệu tăng dần
            _plateIngredientUI.gameObject.SetActive(true);
            _plateIngredientUI.Init(levelData);
            if (_platedVisualSet != null && _carryingItemsLocal.Count > 0) UpdateDishVisualLocally();
        }

        public void SetDirty()
        {
            _isDirty.Value = true;
        }

        public void SetClean()
        {
            _isDirty.Value = false;
        }

        /// <param name="ingredientData"></param>
        /// <param name="ingredientState"></param>
        /// <returns></returns>
        private DishSO GetFirstMatchRecipe(List<IngredientRequirement> ingredients)
        {
            if(ingredients == null || ingredients.Count == 0)
            {
                return null;
            }

            // Ưu tiên công thức khớp ĐÚNG và ĐỦ: nếu không, món con (vd Salad 2 nguyên liệu) luôn bị món lớn hơn
            // (Salad 3 nguyên liệu, đã sort lên trước) "nuốt" và giao hàng bị tính sai món.
            foreach(DishSO recipe in _availableRecipes)
            {
                if(recipe.IsContainAll(ingredients))
                {
                    return recipe;
                }
            }

            // Chưa đủ nguyên liệu: lấy công thức mà đĩa đang hướng tới
            foreach(DishSO recipe in _availableRecipes)
            {
                if(recipe.IsContainAny(ingredients))
                {
                    return recipe;
                }
            }
            return null;
        }

        private void OnCarryingItemsChanged(NetworkListEvent<IngredientRequirementNet> changeEvent)
        {
            // Convert từ Network Data -> Local Data
            List<IngredientRequirement> localList = new List<IngredientRequirement>();
            foreach (var item in _carryingItemsNet)
            {
                IngredientSO so = _ingredientDatabase.GetSOById(item.ingredientId.ToString());
                localList.Add(new IngredientRequirement { ingredient = so, requiredState = item.requiredState });
            }
            _carryingItemsLocal = localList;

            //Tìm công thức, nếu ko có nguyên liệu thì matchingRecipe = null
            _matchingRecipe = GetFirstMatchRecipe(_carryingItemsLocal);

            // Callback này chạy ngay trong NetworkList.Add (server) / ReadDelta (client): lỗi hình ảnh không được phép
            // làm dở dang thao tác trút/ghép món đang chạy.
            try { UpdateDishVisualLocally(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }

        private void UpdateDishVisualLocally()
        {
            // Nếu không có nguyên liệu nào, xóa visual hiện tại
            if (_carryingItemsLocal.Count == 0)
            {
                if (_dishVisual != null)
                {
                    _plateIngredientUI.UpdateIngredientUI(_matchingRecipe, _carryingItemsLocal);
                    LocalItemSpawner.Instance.Local_DespawnItem(_dishVisual.gameObject);
                    _dishVisual = null;
                    _dishVisualSource = null;
                }
                return;
            }

            // World có bảng plated: chọn visual theo bộ nguyên liệu (kể cả bước trung gian chưa thành món)
            if (_platedVisualSet != null)
            {
                UpdatePlatedStageVisual();
                return;
            }

            // Nếu chưa có gameObject visual, tạo mới
            if(_dishVisual == null)
            {
                DishSO recipe = GetFirstMatchRecipe(_carryingItemsLocal);
                if(recipe == null)
                {
                    Debug.LogError("No matching recipe found for the given ingredient. Cannot create dish visual.");
                    return;
                }

                GameObject dishPrefab = recipe.DishPrefab.gameObject;
                GameObject dishInstance = LocalItemSpawner.Instance.Local_SpawnItem(dishPrefab, _holdPoint.position, _holdPoint.rotation);
                dishInstance.transform.SetParent(transform);
                dishInstance.transform.localPosition = Vector3.zero + _holdPoint.localPosition;
                _dishVisual = dishInstance.GetComponent<Dish>();

                if(_dishVisual == null)
                {
                    Debug.LogError("DishPrefab does not have a Dish component. Cannot create dish visual.");
                    return;
                }
            }
            _plateIngredientUI.UpdateIngredientUI(_matchingRecipe, _carryingItemsLocal);

            //Yêu cầu cập nhật lại hình ảnh dựa theo danh sách nguyên liệu hiện có trên đĩa
            _dishVisual.RefreshVisual(_carryingItemsLocal);
        }

        private void UpdatePlatedStageVisual()
        {
            _plateIngredientUI.UpdateIngredientUI(_matchingRecipe, _carryingItemsLocal);

            PlatedVisualSetSO.PlatedStage stage = PlatedVisualResolver.Resolve(_platedVisualSet, _carryingItemsLocal);
            Dish wanted = stage != null ? stage.visual : null;
            if (wanted == _dishVisualSource && (wanted == null || _dishVisual != null)) return;

            if (_dishVisual != null)
            {
                LocalItemSpawner.Instance.Local_DespawnItem(_dishVisual.gameObject);
                _dishVisual = null;
            }
            _dishVisualSource = wanted;
            if (wanted == null) return;

            GameObject instance = LocalItemSpawner.Instance.Local_SpawnItem(wanted.gameObject, _holdPoint.position, _holdPoint.rotation);
            instance.transform.SetParent(transform);
            instance.transform.localPosition = _holdPoint.localPosition;
            instance.transform.localRotation = Quaternion.identity;
            _dishVisual = instance.GetComponent<Dish>();
        }

        private void OnCarrierChanged(NetworkObjectReference previousCarrier, NetworkObjectReference newCarrier)
        {
            GameFeelEvents.Raise(newCarrier.Equals(default) ? FeelEvent.PutDown : FeelEvent.PickUp, transform.position);
            //Nếu newCarrier khác null, -> vật phẩm được nhặt
            ApplyCarriedPhysics(!newCarrier.Equals(default));
        }

        // Nhặt: tắt physics và collider. Thả: bật lại (chỉ server mô phỏng vật lý).
        // Gọi trực tiếp thay vì chỉ dựa vào OnValueChanged, vì ghi cùng giá trị _carrierRef sẽ không kích hoạt callback.
        private void ApplyCarriedPhysics(bool isCarried)
        {
            _plate.Rigidbody.isKinematic = isCarried || !IsServer;
            _plate.Collider.enabled = !isCarried;
        }

        private void OnDirtyStateChanged(bool previousValue, bool newValue)
        {
            if (newValue)
            {
                _plate.SetDirty();
            }
            else
            {
                _plate.SetClean();
            }
        }
        #endregion

        #region ICarrier Implementation
        public ulong NetworkId => _networkId;
        public bool IsCarrying =>   _carryingItemsNet.Count > 0;
        public IHoldable CarryingItem => null;  //Không dùng tới
        public Transform Transform => transform;
        
        public bool CanCarry(IHoldable holdable)
        {
            //Nếu holdable là pot và toàn bộ nguyên liệu được nấu xong + đúng công thức -> true
            PotNetworkAdapter potAdapter = holdable?.GetTransform().GetComponent<PotNetworkAdapter>();
            if(potAdapter != null)
            {
                //Chốt chín/cháy theo đồng hồ nấu ngay lúc này, không dùng trạng thái của frame trước
                potAdapter.Server_SyncCookState();
                if(!potAdapter.IsAllIngredientsCooked || potAdapter.MatchingRecipe == null) return false;

                //Đĩa đã có đồ (vd bánh): đồ trong nồi cộng đồ trên đĩa phải ghép được món và không trùng nguyên liệu
                _ingredientsTemp.Clear();
                _ingredientsTemp.AddRange(_carryingItemsLocal);
                foreach(IngredientRequirement fromPot in potAdapter.IngredientsInPot)
                {
                    if(_carryingItemsLocal.Exists(i => i.ingredient == fromPot.ingredient && i.requiredState == fromPot.requiredState)) return false;
                    _ingredientsTemp.Add(fromPot);
                }
                return GetFirstMatchRecipe(_ingredientsTemp) != null;
            }

            //Nếu holdable không phải là nguyên liệu -> không thể đặt lên đĩa
            IngredientNetworkAdapter ingredientAdapter = holdable?.GetTransform().GetComponent<IngredientNetworkAdapter>();
            if(ingredientAdapter == null) return false;     

            //Nếu là nguyên liệu: kiểm tra xem ghép được với list hiện tại thành món ăn hay không
            IngredientSO ingredientData = ingredientAdapter.IngredientData;
            PreparationState ingredientState = ingredientAdapter.IngredientState;

            _ingredientsTemp.Clear();
            _ingredientsTemp.AddRange(_carryingItemsLocal);
            _ingredientsTemp.Add(new IngredientRequirement { ingredient = ingredientData, requiredState = ingredientState });
            DishSO matchingRecipe = GetFirstMatchRecipe(_ingredientsTemp);
            if(matchingRecipe == null)
            {
                return false;
            }

            //Nếu đã tồn tại nguyên liệu rồi thì ko thêm được
            for(int i = 0; i < _carryingItemsNet.Count; i++)
            {
                var item = _carryingItemsNet[i];
                if(item.ingredientId == ingredientData.IngredientId && item.requiredState == ingredientState)
                {
                    return false;
                }
            }

            return true;
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //Nếu holdable là pot và list nguyên liệu ghép thành món được -> đặt món lên đĩa
            PotNetworkAdapter potAdapter = holdable.GetTransform().GetComponent<PotNetworkAdapter>();
            if(potAdapter != null)
            {
                if(!potAdapter.IsAllIngredientsCooked || potAdapter.MatchingRecipe == null)
                {
                    Debug.LogError("Pot is not ready to be placed on the plate. Either not all ingredients are cooked or no matching recipe found.");
                    return;
                }

                //Cập nhật lại danh sách nguyên liệu đang được mang theo
                //Chụp danh sách rồi làm rỗng nồi TRƯỚC: mọi đường trút món (cầm nồi, cầm đĩa, nồi rơi cạnh đĩa) đều kết thúc
                //với nồi sạch, đã dừng nấu — không còn đồng hồ cháy chạy tiếp trên món đã ra đĩa.
                List<IngredientRequirement> ingredientsInPot = new List<IngredientRequirement>(potAdapter.IngredientsInPot);
                potAdapter.Server_DropItem();
                foreach(var ingredient in ingredientsInPot)
                {
                    _carryingItemsNet.Add(new IngredientRequirementNet { ingredientId = ingredient.ingredient.IngredientId, requiredState = ingredient.requiredState });
                }

                PotPourClientRpc();
                return;
            }
            
            //Nếu holdable không phải pot mà là nguyên liệu 
            IngredientNetworkAdapter ingredientAdapter = holdable.GetTransform().GetComponent<IngredientNetworkAdapter>();
            IngredientSO ingredientData = ingredientAdapter?.IngredientData;
            if(ingredientAdapter == null)
            {
                Debug.LogError("Holdable is not an IngredientNetworkAdapter. Cannot carry.");
                return;
            }
            PreparationState ingredientState = ingredientAdapter.IngredientState;

            //Cập nhật lại danh sách nguyên liệu đang được mang theo
            _carryingItemsNet.Add(new IngredientRequirementNet { ingredientId = ingredientData.IngredientId, requiredState = ingredientState });

            //Xóa nguyên liệu khỏi scene
            NetworkItemSpawner.Instance.Server_DespawnItem(holdable.GetTransform().gameObject);
            IngredientAddedClientRpc();
        }

        // Nguyên liệu đặt lên đĩa bị despawn ngay nên không có PutDown riêng → báo mọi máy
        [ClientRpc]
        private void IngredientAddedClientRpc()
        {
            GameFeelEvents.Raise(FeelEvent.PutDown, transform.position);
        }

        // Server_CarryItem chỉ chạy ở server → báo mọi máy (kể cả host) phát âm trút món ra đĩa
        [ClientRpc]
        private void PotPourClientRpc()
        {
            GameFeelEvents.Raise(FeelEvent.PotPour, transform.position, (int)NetworkObjectId);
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
        }
        #endregion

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
    }
}