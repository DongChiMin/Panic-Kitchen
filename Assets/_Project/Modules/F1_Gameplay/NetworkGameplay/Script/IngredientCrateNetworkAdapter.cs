using PanicKitchen.Core;
using PanicKitchen.Item;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class IngredientCrateNetworkAdapter : NetworkBehaviour, ICarrier
    {
        [SerializeField] private IngredientCrate _ingredientCrate;
        [SerializeField] private int _initialPoolSize = 10;
        [SerializeField] private Transform _holdPoint;
        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _networkId = NetworkObjectId;
            RegisterPrefabToPool();
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
        }

        private void RegisterPrefabToPool()
        {
            IngredientSO data = _ingredientCrate.IngredientData;
            NetworkItemSpawner.Instance.RegisterPrefab(data.GetPrefabForState(PreparationState.Raw), _initialPoolSize);

            if(data.canBeChopped && data.GetPrefabForState(PreparationState.Chopped) != null)
            {
                NetworkItemSpawner.Instance.RegisterPrefab(data.GetPrefabForState(PreparationState.Chopped), _initialPoolSize);
            }

            if(data.canBeCooked && data.GetPrefabForState(PreparationState.Cooked) != null)
            {
                NetworkItemSpawner.Instance.RegisterPrefab(data.GetPrefabForState(PreparationState.Cooked), _initialPoolSize);
            }
        }

        #region ICarrier Implementation

        public ulong NetworkId => _networkId;

        public bool IsCarrying => _carryingItem != null;

        public IHoldable CarryingItem => _carryingItem;

        public bool CanGiveItem => true;    //Thùng này có thể spawn vật phẩm
        public bool IsBeingDisable => false;

        public IHoldable ItemToGive => GetItemToGive();
        public Transform GetHoldPoint() => _holdPoint;

        public Transform Transform => transform;

        private IHoldable _carryingItem;
        private ulong _networkId;
        
        public bool CanCarry(IHoldable holdable)
        {
            //Nếu trên bề mặt đang có đĩa, và player gửi nguyên liệu vào đĩa -> có thể carry
            PlateNetworkAdapter plateAdapter = _carryingItem?.GetTransform().GetComponent<PlateNetworkAdapter>();
            if(plateAdapter != null && plateAdapter.CanCarry(holdable))
            {
                return true;
            }

            return _carryingItem == null; //Chỉ cho phép đặt vật phẩm lên nếu Trên Counter chưa có vật phẩm nào
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //Nếu trên bề mặt đang có đĩa, và player gửi nguyên liệu vào đĩa
            PlateNetworkAdapter plateAdapter = _carryingItem?.GetTransform().GetComponent<PlateNetworkAdapter>();
            if(plateAdapter != null && plateAdapter.CanCarry(holdable))
            {
                plateAdapter.Server_CarryItem(holdable);
                return;
            }

            _carryingItem = holdable;

            //Gắn transform vào điểm giữ đồ của Carrier
            holdable.GetTransform().SetParent(transform);
            holdable.GetTransform().localPosition = Vector3.zero + _holdPoint.localPosition;
            holdable.GetTransform().localRotation = Quaternion.identity;
        }

        public void Server_DropItem()
        {
            if(_carryingItem == null) return;

            // Gỡ transform khỏi điểm giữ đồ của Carrier
            _carryingItem.GetTransform().SetParent(null);
            _carryingItem = null;
        }

        private IHoldable GetItemToGive()
        {
            if (_carryingItem != null)
            {
                return _carryingItem;
            }
            else
            {
                GameObject obj = NetworkItemSpawner.Instance.Server_SpawnItem(_ingredientCrate.IngredientData.rawPrefab, _holdPoint.position, _holdPoint.rotation);
                Server_CarryItem(obj.GetComponent<IHoldable>());
                return _carryingItem;
            }
        }

        #endregion
    }
}