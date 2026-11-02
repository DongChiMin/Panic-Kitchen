using System;
using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Stations
{
    [RequireComponent(typeof(HighlightEmission))]
    public class TrashCan : MonoBehaviour, IHighlightable, ICarrier
    {
        public event Action<IHoldable> ItemReceived;

        [SerializeField] private Transform _holdPoint;
        private HighlightEmission _highlight;
        private ulong _networkId;

        private void Awake()
        {
            _highlight = GetComponent<HighlightEmission>();
        }

        public void SetNetworkId(ulong networkId)
        {
            _networkId = networkId;
        }

        #region IHighlightable Implementation
        public void OnHighlight() => _highlight.OnHighlight();
        public void OnUnhighlight() => _highlight.OnUnhighlight();
        #endregion


        #region ICarrier Implementation
        public ulong NetworkId => _networkId; //ID của client đang cầm vật phẩm
        public IHoldable CarryingItem => null; //Lấy vật phẩm đang được cầm bởi Carrier

        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }

        public bool CanCarry(IHoldable holdable)
        {
            return true; //TrashCan có thể nhận bất kỳ vật phẩm nào từ người chơi
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //Gắn transform vào điểm giữ đồ của Carrier
            holdable.GetTransform().SetParent(transform);
            holdable.GetTransform().localPosition = Vector3.zero + _holdPoint.localPosition;
            holdable.GetTransform().localRotation = Quaternion.identity;

            //Thông báo đã nhận item để network xóa
            ItemReceived.Invoke(holdable);
        }

        public Transform Transform => transform; //Lấy transform của Carrier
        #endregion
    }
}
