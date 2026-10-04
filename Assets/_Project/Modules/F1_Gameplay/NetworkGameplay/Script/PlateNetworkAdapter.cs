using System;
using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Gameplay;
using PanicKitchen.Holdable;
using PanicKitchen.Item;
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

        [Header("References")]
        [SerializeField] private Transform _holdPoint;
        [SerializeField] private IngredientDatabaseSO _ingredientDatabase;
        [SerializeField] private Plate _plate;
        [SerializeField] private IngredientCarrierUI _plateIngredientUI;

        [Header("Debug")]
        [SerializeField] private List<DishSO> _availableRecipes;
        [SerializeField] private Dish _dishVisual;
        [SerializeField] private List<IngredientRequirement> _carryingItemsDebug;
        
        private NetworkVariable<bool> _isDirty = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private NetworkList<IngredientRequirementNet> _carryingItemsNet;
        private NetworkVariable<NetworkObjectReference> _carrierRef = new NetworkVariable<NetworkObjectReference>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private ulong _networkId;
        #endregion


        #region Unity Methods
        void Awake()
        {
            _availableRecipes = new List<DishSO>();
            _dishVisual = null;
            _carryingItemsNet = new NetworkList<IngredientRequirementNet>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
            _carryingItemsDebug = new List<IngredientRequirement>();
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
            PlateManager.Instance.RegisterPlate(this);

            //Xử lý nguyên liệu
            _carryingItemsNet.OnListChanged += OnCarryingItemsChanged;

            // Nếu Client vào muộn (Late-Join), tự render lại trạng thái hiện tại
            if (!IsServer)
            {
                RefreshPlateVisualFromNetworkList();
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
            _plateIngredientUI.gameObject.SetActive(true);
            _plateIngredientUI.Init(levelData);
        }

        public void SetDirty()
        {
            _isDirty.Value = true;
        }

        public void SetClean()
        {
            _isDirty.Value = false;
        }

        /// <summary>
        /// Tìm công thức đầu tiền phù hợp với nguyên liệu và trạng thái đã cho
        /// </summary>
        /// <param name="ingredientData"></param>
        /// <param name="ingredientState"></param>
        /// <returns></returns>
        private DishSO GetFirstMatchRecipe(IngredientSO ingredientData, PreparationState ingredientState)
        {
            foreach(DishSO recipe in _availableRecipes)
            {
                if(recipe.IsContain(ingredientData, ingredientState))
                {
                    return recipe;
                }
            }
            return null;
        }

        private void OnCarryingItemsChanged(NetworkListEvent<IngredientRequirementNet> changeEvent)
        {
            RefreshPlateVisualFromNetworkList();
        }

        private void RefreshPlateVisualFromNetworkList()
        {
            // Convert từ Network Data -> Local Data để hiển thị Visual
            List<IngredientRequirement> localList = new List<IngredientRequirement>();
            foreach (var item in _carryingItemsNet)
            {
                IngredientSO so = _ingredientDatabase.GetSOById(item.ingredientId.ToString());
                localList.Add(new IngredientRequirement { ingredient = so, requiredState = item.requiredState });
            }

            #if UNITY_EDITOR
            _carryingItemsDebug = localList;
            #endif

            // Client tự làm mới visual của Dish
            UpdateDishVisualLocally(localList);
        }

        private void UpdateDishVisualLocally(List<IngredientRequirement> localList)
        {
            // Nếu không có nguyên liệu nào, xóa visual hiện tại
            if (localList.Count == 0)
            {
                if (_dishVisual != null)
                {
                    _plateIngredientUI.UpdateIngredientUI(localList);
                    LocalItemSpawner.Instance.Local_DespawnItem(_dishVisual.gameObject);
                    _dishVisual = null;
                }
                return;
            }

            // Nếu chưa có gameObject visual, tạo mới
            if(_dishVisual == null)
            {
                DishSO recipe = GetFirstMatchRecipe(localList[0].ingredient, localList[0].requiredState);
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
            _plateIngredientUI.UpdateIngredientUI(localList);

            //Yêu cầu cập nhật lại hình ảnh dựa theo danh sách nguyên liệu hiện có trên đĩa
            _dishVisual.RefreshVisual(localList);
        }

        private void OnCarrierChanged(NetworkObjectReference previousCarrier, NetworkObjectReference newCarrier)
        {
            //Nếu newCarrier khác null, -> vật phẩm được nhặt
            if (!newCarrier.Equals(default))
            {
                // Nếu vật phẩm được nhặt, Tắt physics và collider
                _plate.Rigidbody.isKinematic = true;
                _plate.Collider.enabled = false;
            }
            else
            {
                // Nếu vật phẩm bị thả, bật physics và collider
                _plate.Rigidbody.isKinematic = false;
                _plate.Collider.enabled = true;
            }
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
            //Nếu holdable là pot và list nguyên liệu đúng công thức của nồi -> trả true
            PotNetworkAdapter potAdapter = holdable?.GetTransform().GetComponent<PotNetworkAdapter>();
            if(potAdapter != null)
            {
                List<IngredientRequirement> ingredientsInPot = potAdapter.IngredientsInPot;
                foreach(var recipe in _availableRecipes)
                {
                    if(recipe.IsContainAllCooked(ingredientsInPot))
                    {
                        return true;
                    }
                }
            }

            //Nếu holdable không phải là nguyên liệu -> không thể đặt lên đĩa
            IngredientNetworkAdapter ingredientAdapter = holdable?.GetTransform().GetComponent<IngredientNetworkAdapter>();
            if(ingredientAdapter == null) return false;     

            //Nếu Không có công thức nào phù hợp với nguyên liệu này -> không thể đặt lên đĩa
            IngredientSO ingredientData = ingredientAdapter.IngredientData;
            PreparationState ingredientState = ingredientAdapter.IngredientState;
            DishSO matchingRecipe = GetFirstMatchRecipe(ingredientData, ingredientState);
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
                List<IngredientRequirement> ingredientsInPot = potAdapter.IngredientsInPot;
                foreach(var recipe in _availableRecipes)
                {
                    if(recipe.IsContainAllCooked(ingredientsInPot))
                    {
                        //Cập nhật lại danh sách nguyên liệu đang được mang theo
                        _carryingItemsNet.Clear();
                        foreach(var ingredient in ingredientsInPot)
                        {
                            _carryingItemsNet.Add(new IngredientRequirementNet { ingredientId = ingredient.ingredient.IngredientId, requiredState = ingredient.requiredState });
                        }

                        return;
                    }
                }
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
            DishSO matchingRecipe = GetFirstMatchRecipe(ingredientData, ingredientState);
            if(matchingRecipe == null)
            {
                Debug.LogError("No matching recipe found for the given ingredient. Cannot carry.");
                return;
            }

            //Cập nhật lại danh sách nguyên liệu đang được mang theo
            _carryingItemsNet.Add(new IngredientRequirementNet { ingredientId = ingredientData.IngredientId, requiredState = ingredientState });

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
        }

        public void Server_OnPickedUp(ICarrier newCarrier)
        {
            ulong carrierId = newCarrier.NetworkId;
            if(NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(carrierId, out NetworkObject netObj))
            {
                _carrierRef.Value = new NetworkObjectReference(netObj);
                return;
            }
            Debug.LogError($"Cannot find NetworkObject for carrierId {carrierId}. Pickup failed.");
        }
        #endregion
    }
}