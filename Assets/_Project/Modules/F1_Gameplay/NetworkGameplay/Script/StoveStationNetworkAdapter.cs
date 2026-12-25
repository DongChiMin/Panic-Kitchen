using PanicKitchen.Core;
using PanicKitchen.Feel;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class StoveStationNetworkAdapter : NetworkBehaviour, ICarrier, IDropper
    {
        [SerializeField] private Transform _holdPoint;
        [Tooltip("Object lửa của bếp (PFX_PanFire). Mặc định tắt, chỉ bật khi nồi trên bếp đang nấu.")]
        [SerializeField] private GameObject _fireVisual;

        private ulong _networkId;
        private IHoldable _carryingItem;

        // Server ghi, client đọc: lửa bật khi nồi trên bếp đang nấu
        private readonly NetworkVariable<bool> _isFireOn = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _networkId = NetworkObjectId;
            _isFireOn.OnValueChanged += OnFireChanged;
            SetFireVisible(_isFireOn.Value);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _isFireOn.OnValueChanged -= OnFireChanged;
        }

        private void Update()
        {
            if (!IsServer) return;

            bool isHeating = IsPotCooking();
            if (_isFireOn.Value != isHeating)
            {
                _isFireOn.Value = isHeating;
            }
        }

        private bool IsPotCooking()
        {
            PotNetworkAdapter carryingPot = _carryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            return carryingPot != null && carryingPot.IsCooking;
        }

        private void OnFireChanged(bool previousValue, bool newValue)
        {
            GameFeelEvents.Raise(newValue ? FeelEvent.FireOn : FeelEvent.FireOff, transform.position, GetInstanceID());
            SetFireVisible(newValue);
        }

        private void SetFireVisible(bool isVisible)
        {
            if (_fireVisual != null)
            {
                _fireVisual.SetActive(isVisible);
            }
        }

        /// <summary>
        /// Đặt vật phẩm có sẵn lên bếp ngay khi level bắt đầu (ví dụ Pot). Chỉ server gọi, qua LevelAnchor.
        /// </summary>
        public void Server_SpawnInitialItem(GameObject itemPrefab)
        {
            if (!IsServer || itemPrefab == null) return;

            // Đăng ký prefab trước (async), sau đó mới spawn lên bếp
            NetworkItemSpawner.Instance.RegisterPrefab(itemPrefab, 1, () => SpawnInitialItem(itemPrefab));
        }

        private void SpawnInitialItem(GameObject itemPrefab)
        {
            if (_carryingItem != null) return;

            GameObject itemInstance = NetworkItemSpawner.Instance.Server_SpawnItem(itemPrefab, transform.position, transform.rotation);
            IHoldable item = itemInstance != null ? itemInstance.GetComponent<IHoldable>() : null;
            if (item == null)
            {
                Debug.LogError($"StoveStationNetworkAdapter: '{itemPrefab.name}' không có IHoldable — không đặt được lên bếp.", this);
                return;
            }

            Server_CarryItem(item);
            item.Server_OnPickedUp(this);
        }

        #region ICarrier Implementation
        public ulong NetworkId => _networkId;
        public IHoldable CarryingItem => _carryingItem;
        public Transform Transform => transform;
        
        public bool CanCarry(IHoldable holdable)
        {
            //Nếu holdable là nguyên liệu, và trên bề mặt đang có nồi
            PotNetworkAdapter carryingPot = _carryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            if(carryingPot != null)
            {
                return carryingPot.CanCarry(holdable);
            }

            //Ngoài ra nếu không phải nồi thì ko carry được
            PotNetworkAdapter incomingPot = holdable.GetTransform().GetComponent<PotNetworkAdapter>();
            if(incomingPot == null)
            {
                return false;
            }

            return _carryingItem == null; //Chỉ cho phép đặt vật phẩm lên nếu Trên Counter chưa có vật phẩm nào
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //Nếu trên bề mặt đang có nồi, và player gửi nguyên liệu vào nồi
            PotNetworkAdapter potAdapter = _carryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            if(potAdapter != null && potAdapter.CanCarry(holdable))
            {
                potAdapter.Server_CarryItem(holdable);
            }
            //Nếu không, gắn holdable (Nồi) lên Counter
            else
            {
                _carryingItem = holdable;

                //Gắn transform vào điểm giữ đồ của Carrier
                holdable.GetTransform().SetParent(transform);
                holdable.GetTransform().localPosition = Vector3.zero + _holdPoint.localPosition;
                holdable.GetTransform().localRotation = Quaternion.identity;
            }

            Invoke(nameof(PotCook), 0.1f); //Đợi 1 frame để nồi nhận nguyên liệu trước khi bắt đầu nấu
        }

        private void PotCook()
        {
            //Nếu nồi có nhiều hơn 1 nguyên liệu -> ra lệnh cho nồi tự nấu
            //Nồi có thể đã bị nhấc đi trong 0.1s chờ
            PotNetworkAdapter carryingPot = _carryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            if (carryingPot != null && carryingPot.IsCarrying)
            {
                carryingPot.Server_StartCooking();
            }
        }

        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }
        #endregion

        #region IDropper Implementation
        public bool CanDropItem => _carryingItem != null;
        public IHoldable ItemToDrop => _carryingItem;

        public void Server_DropItem()
        {
            if (_carryingItem == null) return;

            //Nếu đang có nồi, ra lệnh cho nồi dừng nấu
            PotNetworkAdapter carryingPot = _carryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            if (carryingPot != null)
            {
                carryingPot.Server_StopCooking();
            }
            
           // Gỡ transform khỏi điểm giữ đồ của Carrier
            _carryingItem.GetTransform().SetParent(null);
            _carryingItem = null;
        }
        #endregion
    }
}