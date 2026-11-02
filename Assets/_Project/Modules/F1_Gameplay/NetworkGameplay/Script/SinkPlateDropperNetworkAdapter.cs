using System;
using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class SinkPlateDropperNetworkAdapter : NetworkBehaviour, IDropper, ICarrier
    {
        [SerializeField] private float _offsetPlatePos = 0.06f;
        [SerializeField] private Transform _holdPoint;
        [SerializeField] private PlateNetworkAdapter _platePrefab;
        private Stack<IHoldable> _carryingItem = new Stack<IHoldable>();
        private ulong _networkId;
        
        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _networkId = NetworkObjectId;
            SinkNetworkAdapter.OnWashCompleted += HandleWashCompleted;
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            SinkNetworkAdapter.OnWashCompleted -= HandleWashCompleted;
        }

        private void HandleWashCompleted(SinkNetworkAdapter sink)
        {
            if(!IsServer) return;

            //Event là static nên chỉ xử lý khi bồn rửa vừa xong thuộc cùng SinkStation với carrier này
            if(sink.NetworkObject != NetworkObject) return;

            Debug.Log("HandleWashCompleted called in SinkPlateDropperNetworkAdapter");

            GameObject obj = NetworkItemSpawner.Instance.Server_SpawnItem(_platePrefab.gameObject, transform.position, transform.rotation);
            PlateNetworkAdapter newPlate = obj.GetComponent<PlateNetworkAdapter>();
            IHoldable holdable = obj.GetComponent<IHoldable>();

            //Chuyển trạng thái sạch cho đĩa
            if(newPlate != null)
            {
                newPlate.SetClean();
            }

            //Hành động carrier nhặt vật phẩm
            Server_CarryItem(holdable);
            holdable.Server_OnPickedUp(this);
        }

        #region ICarrier Implementation
        public ulong NetworkId => _networkId;
        public IHoldable CarryingItem => _carryingItem.Count > 0 ? _carryingItem.Peek() : null;
        public Transform GetHoldPoint() => _holdPoint;
        public Transform Transform => transform;
        
        public bool CanCarry(IHoldable holdable)
        {
            return false;   //Không cho phép người chơi đưa vật phẩm cho sinkPlate này
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            _carryingItem.Push(holdable);

            int stackCount = _carryingItem.Count;
            float offset = _offsetPlatePos * (stackCount - 1);

            // NGO chỉ cho parent vào object có NetworkObject, mà PlateCarrier là object con của SinkStation
            // nên gắn vào NetworkObject rồi đặt vị trí theo holdPoint.
            Transform networkRoot = NetworkObject.transform;
            holdable.GetTransform().SetParent(networkRoot);
            holdable.GetTransform().localPosition = networkRoot.InverseTransformPoint(_holdPoint.position) + offset * Vector3.up;
            holdable.GetTransform().localRotation = Quaternion.identity;
        }

        #endregion

        #region IDropper Implementation
        public bool CanDropItem => _carryingItem.Count > 0;    //Chỉ nhặt được khi đã có đĩa sạch
        public IHoldable ItemToDrop => _carryingItem.Count > 0 ? _carryingItem.Peek() : null;

        public void Server_DropItem()
        {
            if(_carryingItem.Count == 0) return;

            IHoldable itemToDrop = _carryingItem.Pop();

            // Gỡ transform khỏi điểm giữ đồ của Carrier
            itemToDrop.GetTransform().SetParent(null);
        }

        #endregion
    }
}