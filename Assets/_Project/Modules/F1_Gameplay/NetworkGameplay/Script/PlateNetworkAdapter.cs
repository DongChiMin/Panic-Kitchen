using System;
using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Item;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class PlateNetworkAdapter : NetworkBehaviour, IHoldable, ICarrier
    {
        #region Recipe Dish
        [SerializeField] private Transform _holdPoint;

        [Header("Debug")]
        [SerializeField] private List<DishSO> _availableRecipes;
        [SerializeField] private bool _isBeingDisable;

        private List<IngredientRequirement> _carryingItems = new List<IngredientRequirement>();
        private Dish _dishVisual;

        public void Init(LevelSO levelData)
        {
            _availableRecipes = levelData.availableRecipes;
        }

        #endregion

        private DishSO GetMatchingRecipe(IngredientSO ingredientData, PreparationState ingredientState)
        {
            foreach(DishSO recipe in _availableRecipes)
            {
                if(recipe.IsDishMatch(ingredientData, ingredientState))
                {
                    return recipe;
                }
            }
            return null;
        }

        #region ICarrier Implementation
        public ulong NetworkId => _networkId;

        public bool IsCarrying => _carryingItems.Count > 0;

        public IHoldable CarryingItem => null;  //Không dùng tới

        public bool CanGiveItem => false;    //Không thể đưa item

        public IHoldable ItemToGive => null;

        public Transform Transform => transform;

        private ulong _networkId;
        public bool IsBeingDisable => _isBeingDisable;
        
        public bool CanCarry(IHoldable holdable)
        {
            //Nếu holdable không phải là nguyên liệu -> không thể đặt lên đĩa
            IngredientNetworkAdapter ingredientAdapter = holdable?.GetTransform().GetComponent<IngredientNetworkAdapter>();
            if(ingredientAdapter == null) return false;     

            //Nếu Không có công thức nào phù hợp với nguyên liệu này -> không thể đặt lên đĩa
            IngredientSO ingredientData = ingredientAdapter.IngredientData;
            PreparationState ingredientState = ingredientAdapter.IngredientState;
            DishSO matchingRecipe = GetMatchingRecipe(ingredientData, ingredientState);
            if(matchingRecipe == null)
            {
                return false;
            }

            //Nếu đã tồn tại nguyên liệu rồi thì ko thêm được
            if(_carryingItems.Exists(item => item.ingredient == ingredientData && item.requiredState == ingredientState))
            {
                return false;                   
            }

            return true;
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //Xác định holdable là nguyên liệu cho món nào
            IngredientNetworkAdapter ingredientAdapter = holdable.GetTransform().GetComponent<IngredientNetworkAdapter>();
            IngredientSO ingredientData = ingredientAdapter?.IngredientData;
            PreparationState ingredientState = ingredientAdapter.IngredientState;
            if(ingredientAdapter == null)
            {
                Debug.LogError("Holdable is not an IngredientNetworkAdapter. Cannot carry.");
                return;
            }
            DishSO matchingRecipe = GetMatchingRecipe(ingredientData, ingredientState);
            if(matchingRecipe == null)
            {
                Debug.LogError("No matching recipe found for the given ingredient. Cannot carry.");
                return;
            }
            //Cập nhật lại danh sách nguyên liệu đang được mang theo
            _carryingItems.Add(new IngredientRequirement { ingredient = ingredientData, requiredState = ingredientState });

            //Xóa nguyên liệu khỏi scene
            NetworkItemSpawner.Instance.Server_DespawnItem(holdable.GetTransform().gameObject);

            //Hiển thị hình ảnh lên đĩa
            if(_dishVisual == null)
            {
                _dishVisual = NetworkItemSpawner.Instance.Server_SpawnItem(matchingRecipe.DishPrefab.gameObject, _holdPoint.position, Quaternion.identity).GetComponent<Dish>();
                _dishVisual.transform.SetParent(transform);
                _dishVisual.transform.localPosition = Vector3.zero + _holdPoint.localPosition;
            }

            //Yêu cầu cập nhật lại hình ảnh dựa theo danh sách nguyên liệu hiện có trên đĩa
            _dishVisual.RefreshVisual(_carryingItems);
        }

        public void Server_DropItem()
        {
            if (_dishVisual != null)
            {
                NetworkItemSpawner.Instance.Server_DespawnItem(_dishVisual.gameObject);
                _dishVisual = null;
            }

            _carryingItems.Clear();
        }

        public Transform GetHoldPoint()
        {
            Debug.LogWarning("PlateNetworkAdapter does not support GetHoldPoint. Use Server_DropSpecificItem instead.");
            return null;
        }
        #endregion

        #region Holdable 
        [SerializeField] private Plate _plate;
        NetworkVariable<NetworkObjectReference> _carrierRef = new NetworkVariable<NetworkObjectReference>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            // Nếu là Client: Tắt mô phỏng vật lý chủ động để không bị lệch với Server
            if (!IsServer)
            {
                _plate.Rigidbody.isKinematic = true;
            }

            _carrierRef.OnValueChanged += OnCarrierChanged;
            PlateManager.Instance.RegisterPlate(this);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            _carrierRef.OnValueChanged -= OnCarrierChanged;
            OnDespawn?.Invoke(this);
        }

        private void OnCarrierChanged(NetworkObjectReference previousCarrier, NetworkObjectReference newCarrier)
        {
            //Nếu newCarrier khác null, -> vật phẩm được nhặt
            if (!newCarrier.Equals(default))
            {
                // Nếu vật phẩm được nhặt, Tắt physics và collider
                _plate.Rigidbody.isKinematic = true;
                _plate.Collider.enabled = false;
                OnDespawn?.Invoke(this);
                
                _isBeingDisable = true; // Đánh dấu rằng vật phẩm đang bị vô hiệu hóa
            }
            else
            {
                // Nếu vật phẩm bị thả, bật physics và collider
                _plate.Rigidbody.isKinematic = false;
                _plate.Collider.enabled = true;

                _isBeingDisable = false; // Đánh dấu rằng vật phẩm không còn bị vô hiệu hóa
            }
        }

        #region IHoldable implementation
        public bool IsPickedUp => !_carrierRef.Value.Equals(default);

        public event Action<IHoldable> OnDespawn;

        public bool CanBePickedUp(ulong clientId)
        {
            return _carrierRef.Value.Equals(default);
        }

        public void ClearParent()
        {
            transform.SetParent(null);
        }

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
        #endregion
    }
}