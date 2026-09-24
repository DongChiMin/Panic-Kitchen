using System.Collections.Generic;
using PanicKitchen.Core;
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
        public bool IsCarrying => _carryingItemsNet.Count > 0;
        [SerializeField] private Pot _pot;
        [SerializeField] private IngredientCarrierUI _plateIngredientUI;
        [SerializeField] private IngredientDatabaseSO _ingredientDatabase;
        [SerializeField] private Renderer _potLiquid;
        [Header("Debug")]
        [SerializeField] private List<IngredientRequirement> _carryingItemsDebug;
        [SerializeField] private List<DishSO> _availableRecipes;

        private NetworkVariable<NetworkObjectReference> _carrierRef = new NetworkVariable<NetworkObjectReference>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private NetworkList<IngredientRequirementNet> _carryingItemsNet = new NetworkList<IngredientRequirementNet>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private ulong _networkId;

        void Awake()
        {
            _potLiquid.gameObject.SetActive(false);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
        
            _networkId = NetworkObjectId;
            _carrierRef.OnValueChanged += HandleCarrierChanged;
            _carryingItemsNet.OnListChanged += HandleCarryingItemsChanged;

            PotManager.Instance.RegisterPot(this);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
        
            _carrierRef.OnValueChanged -= HandleCarrierChanged;
            _carryingItemsNet.OnListChanged -= HandleCarryingItemsChanged;
        }

        public void Init(LevelSO levelData)
        {
            _availableRecipes = levelData.availableRecipes;
            _plateIngredientUI.gameObject.SetActive(true);
            _plateIngredientUI.Init(levelData);
        }

        private void HandleCarrierChanged(NetworkObjectReference previousCarrier, NetworkObjectReference newCarrier)
        {
            //Nếu newCarrier khác null, -> vật phẩm được nhặt
            if (!newCarrier.Equals(default))
            {
                // Nếu vật phẩm được nhặt, Tắt physics và collider
                _pot.Rigidbody.isKinematic = true;
                _pot.Collider.enabled = false;
            }
            else
            {
                // Nếu vật phẩm bị thả, bật physics và collider
                _pot.Rigidbody.isKinematic = false;
                _pot.Collider.enabled = true;
            }
        }

        private void HandleCarryingItemsChanged(NetworkListEvent<IngredientRequirementNet> changeEvent)
        {
            // Chuyển từ list id sang list đối tượng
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
                _plateIngredientUI.UpdateIngredientUI(localList);
                _potLiquid.gameObject.SetActive(false);
                return;
            }

            //Hiển thị liquid và set màu dựa theo màu các nguyên liệu
            _potLiquid.gameObject.SetActive(true);
            _potLiquid.material.color = GetAverageColor(localList);

            // Cập nhật UI hiển thị nguyên liệu trong nồi
            _plateIngredientUI.UpdateIngredientUI(localList);
        }

        private Color GetAverageColor(List<IngredientRequirement> ingredients)
        {
            Color mixedColor = ingredients[0].ingredient.Color;
        
            for (int i = 1; i < ingredients.Count; i++)
            {
                mixedColor = Color.Lerp(mixedColor, ingredients[i].ingredient.Color, 0.5f);
            }

            return mixedColor;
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


        #region ICarrier Implementation
        public ulong NetworkId => _networkId;
        public IHoldable CarryingItem => null;  //Không dùng tới
        public Transform Transform => transform;
        
        public bool CanCarry(IHoldable holdable)
        {
            Debug.Log($"PotNetworkAdapter.CanCarry called with holdable: {holdable?.GetTransform().name}");
            //Nếu holdable không phải là nguyên liệu -> không thể đặt vào nồi
            IngredientNetworkAdapter ingredientAdapter = holdable?.GetTransform().GetComponent<IngredientNetworkAdapter>();
            if(ingredientAdapter == null) return false;

            Debug.Log($"PotNetworkAdapter.CanCarry: holdable is an IngredientNetworkAdapter with IngredientId: {ingredientAdapter.IngredientData.IngredientId} and PreparationState: {ingredientAdapter.IngredientState}");
            //Nếu là loại nguyên liệu ko thể nấu -> không thể đặt vào nồi
            IngredientSO ingredientData = ingredientAdapter.IngredientData;
            PreparationState ingredientState = ingredientAdapter.IngredientState;
            if(!ingredientData.canBeCooked) return false;

            Debug.Log($"PotNetworkAdapter.CanCarry: ingredient can be cooked: {ingredientData.canBeCooked}");
            //Nếu nguyên liệu vừa có thể thái vừa có thể nấu -> phải được thái trước khi nấu
            if(ingredientData.canBeChopped && ingredientData.canBeCooked && ingredientState != PreparationState.Chopped) return false;
            
            Debug.Log($"PotNetworkAdapter.CanCarry: ingredient can be chopped: {ingredientData.canBeChopped}, ingredient can be cooked: {ingredientData.canBeCooked}, ingredient state: {ingredientState}");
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
            //Lấy thông tin nguyên liệu từ holdable
            IngredientNetworkAdapter ingredientAdapter = holdable.GetTransform().GetComponent<IngredientNetworkAdapter>();
            IngredientSO ingredientData = ingredientAdapter?.IngredientData;
            PreparationState ingredientState = ingredientAdapter.IngredientState;
            if(ingredientAdapter == null)
            {
                Debug.LogError("Holdable is not an IngredientNetworkAdapter. Cannot carry.");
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
    }
}