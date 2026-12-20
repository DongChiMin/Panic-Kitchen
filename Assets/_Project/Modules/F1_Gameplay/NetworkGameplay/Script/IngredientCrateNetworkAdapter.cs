using PanicKitchen.Core;
using PanicKitchen.Item;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class IngredientCrateNetworkAdapter : NetworkBehaviour, ICarrier, IDropper
    {
        [SerializeField] private IngredientCrate _ingredientCrate;
        [SerializeField] private int _initialPoolSize = 10;
        [SerializeField] private Transform _holdPoint;

        private IHoldable _carryingItem;
        private ulong _networkId;

        /// <summary>Nguyên liệu của thùng này (tutorial dùng để chỉ đúng thùng cà chua).</summary>
        public IngredientSO IngredientData => _ingredientCrate != null ? _ingredientCrate.IngredientData : null;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _networkId = NetworkObjectId;

            // Đăng ký pool là việc của server (NetworkItemSpawner.RegisterPrefab là API server-only).
            // Client không có NetworkItemSpawner.Instance trong scene Gameplay ở thời điểm này → NRE.
            if (!IsServer) return;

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

        private IHoldable GetItemToDrop()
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

        #region ICarrier Implementation
        public ulong NetworkId => _networkId;
        public IHoldable CarryingItem => _carryingItem;
        public Transform GetHoldPoint() => _holdPoint;
        public Transform Transform => transform;
        
        public bool CanCarry(IHoldable holdable)
        {
            //Nếu trên bề mặt đang có đĩa, và player gửi nguyên liệu vào đĩa -> có thể carry
            PlateNetworkAdapter plateAdapter = _carryingItem?.GetTransform().GetComponent<PlateNetworkAdapter>();
            if(plateAdapter != null && plateAdapter.CanCarry(holdable))
            {
                return true;
            }

            //Nếu trên bề mặt đang có nồi, và player gửi nguyên liệu vào nồi -> có thể carry
            PotNetworkAdapter potAdapter = _carryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            if(potAdapter != null && potAdapter.CanCarry(holdable))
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

            //Nếu trên bề mặt đang có nồi, và player gửi nguyên liệu vào nồi
            PotNetworkAdapter potAdapter = _carryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            if(potAdapter != null && potAdapter.CanCarry(holdable))
            {
                potAdapter.Server_CarryItem(holdable);
                return;
            }

            _carryingItem = holdable;

            //Gắn transform vào điểm giữ đồ của Carrier
            holdable.GetTransform().SetParent(transform);
            holdable.GetTransform().localPosition = Vector3.zero + _holdPoint.localPosition;
            holdable.GetTransform().localRotation = Quaternion.identity;
        }

        #endregion

        #region IDropper Implementation
        public bool CanDropItem => true;    //Thùng này có thể spawn vật phẩm
        public IHoldable ItemToDrop => GetItemToDrop();

        public void Server_DropItem()
        {
            if(_carryingItem == null) return;

            // Gỡ transform khỏi điểm giữ đồ của Carrier
            _carryingItem.GetTransform().SetParent(null);
            _carryingItem = null;
        }

        #endregion
    }
}