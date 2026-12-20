using System;
using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Feel;
using PanicKitchen.Item;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class PlateStationNetworkAdapter : NetworkBehaviour, ICarrier, IDropper
    {
        [SerializeField] private PlateNetworkAdapter _platePrefab;
        [SerializeField] private LevelSO _levelSO;
        [SerializeField] private float _respawnTime = 5f;
        [SerializeField] private Transform _holdPoint;
        [SerializeField] private float _offsetPlatePos = 0.06f;

        private bool _plateBeDirty = false;
        private ulong _networkId;
        private Stack<IHoldable> _carryingItem = new Stack<IHoldable>();

        void Awake()
        {
            _levelSO = GameplayLevelSelection.Resolve(_levelSO);
            _plateBeDirty = _levelSO.PlateBeDirty;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _networkId = NetworkObjectId;

            // DeliveryCounter spawn động từ LevelLoader nên có thể đến sau station này.
            if (DeliveryCounterNetworkAdapter.Instance != null)
                DeliveryCounterNetworkAdapter.Instance.OnPlateDelivered += HandlePlateDelivered;
            else
                DeliveryCounterNetworkAdapter.OnInstanceSpawned += HandleDeliveryCounterSpawned;

            // Level cấu hình sẵn đĩa trong bệ (vd tutorial): xếp đĩa sạch ngay từ đầu.
            int stock = _levelSO != null ? _levelSO.plateStationStock : 0;
            if (IsServer && stock > 0 && _platePrefab != null)
                NetworkItemSpawner.Instance.RegisterPrefab(_platePrefab.gameObject, stock, () => SpawnStockedPlates(stock));
        }

        private void SpawnStockedPlates(int count)
        {
            if (!IsServer || !IsSpawned) return;
            for (int i = 0; i < count; i++) SpawnPlateIntoStation();
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            if (DeliveryCounterNetworkAdapter.Instance != null)
                DeliveryCounterNetworkAdapter.Instance.OnPlateDelivered -= HandlePlateDelivered;
            DeliveryCounterNetworkAdapter.OnInstanceSpawned -= HandleDeliveryCounterSpawned;
        }

        private void HandleDeliveryCounterSpawned(DeliveryCounterNetworkAdapter counter)
        {
            counter.OnPlateDelivered += HandlePlateDelivered;
        }

        private void HandlePlateDelivered(PlateNetworkAdapter plate)
        {
            if(!IsServer) return;

            StartCoroutine(RespawnPlateAfterDelay(plate, _respawnTime));
        }

        IEnumerator RespawnPlateAfterDelay(PlateNetworkAdapter plate, float delay)
        {
            yield return new WaitForSeconds(delay);
            SpawnPlateIntoStation();
            PlateAppearedClientRpc();
        }

        // Đĩa mới hiện ra sau khi giao món: dùng chung âm "rửa xong đĩa" (PlateWashed). Chỉ server sinh đĩa → báo mọi máy.
        [ClientRpc]
        private void PlateAppearedClientRpc()
        {
            GameFeelEvents.Raise(FeelEvent.PlateWashed, transform.position, (int)NetworkObjectId);
        }

        // Sinh một đĩa (sạch, hoặc bẩn nếu level bật đĩa bẩn) và xếp lên chồng đĩa của bệ.
        private void SpawnPlateIntoStation()
        {
            GameObject obj = NetworkItemSpawner.Instance.Server_SpawnItem(_platePrefab.gameObject, transform.position, transform.rotation);
            PlateNetworkAdapter newPlate = obj.GetComponent<PlateNetworkAdapter>();
            IHoldable holdable = obj.GetComponent<IHoldable>();

            if(newPlate != null)
            {
                if (_plateBeDirty) newPlate.SetDirty(); // level không bật đĩa bẩn → trả đĩa sạch
            }
            else
            {
                Debug.LogWarning($"PlateStationNetworkAdapter: The spawned object does not have a PlateNetworkAdapter component.");
            }
 
            if (holdable != null)
            {
                Server_CarryItem(holdable);
                holdable.Server_OnPickedUp(this);
            }
            else
            {
                Debug.LogWarning($"PlateStationNetworkAdapter: The spawned object does not have an IHoldable component.");
            }
        }

        #region ICarrier Implementation
        public ulong NetworkId => _networkId; //ID của client đang cầm vật phẩm
        public IHoldable CarryingItem => _carryingItem.Count > 0 ? _carryingItem.Peek() : null; //Lấy vật phẩm đang được cầm bởi Carrier
        public Transform Transform => transform; //Lấy transform của Carrier
        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }

        public bool CanCarry(IHoldable holdable)
        {
            return false;   //Không cho phép cầm vật phẩm từ bên ngoài
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            _carryingItem.Push(holdable);

            int stackCount = _carryingItem.Count;
            float offset = _offsetPlatePos * (stackCount - 1);

            // Xếp theo hướng của HoldPoint: HoldPoint xoay trên prefab (đĩa dựng đứng trong giá) thì đĩa xếp thành hàng dọc khe giá.
            holdable.GetTransform().SetParent(transform);
            holdable.GetTransform().localPosition = _holdPoint.localPosition + _holdPoint.localRotation * (offset * Vector3.up);
            holdable.GetTransform().localRotation = _holdPoint.localRotation;
        }
        #endregion

        #region IDropper Implementation
        public bool CanDropItem => _carryingItem.Count > 0; //Kiểm tra xem Carrier có thể đưa vật phẩm hay không
        public IHoldable ItemToDrop => _carryingItem.Count > 0 ? _carryingItem.Peek() : null; //Lấy vật phẩm từ Carrier
        
        public void Server_DropItem()
        {
            if (_carryingItem.Count > 0)
            {
                _carryingItem.Pop();
            }
            else
            {
                Debug.LogWarning($"PlateStationNetworkAdapter: No item to drop.");
            }
        }
        #endregion

    }
}
