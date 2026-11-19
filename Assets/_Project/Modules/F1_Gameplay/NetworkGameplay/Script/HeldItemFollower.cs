using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Gắn lên Plate / Pot / Ingredient. Ép đồ bám đúng vị trí của carrier đang giữ nó ở LateUpdate:
    /// - Player: bám HoldPoint trên tay. NetworkTransform của item nội suy độc lập với NetworkTransform của Player
    ///   nên đồ cầm trên tay bị rung/nhảy; bám theo bản đã nội suy của Player thì hết lệch nhịp.
    /// - Station 1 ô (CounterTop, Stove, ChoppingBoard, IngredientCrate...): đặt đúng pose server đã tính
    ///   (localPosition = holdPoint.localPosition, localRotation = identity). Client trước đây nhận vị trí qua
    ///   NetworkTransform sau khi NGO reparent (world-position-stays) nên đồ nằm lệch khỏi tâm mặt bàn.
    /// Station xếp chồng (PlateStation, SinkPlateDropper) tự tính offset theo số đĩa nên không đụng vào.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class HeldItemFollower : MonoBehaviour
    {
        private PlayerActionNetworkAdapter _player;
        private ICarrier _station;

        // NGO reparent item dưới NetworkObject của carrier khi cầm/đặt và gỡ ra khi thả → bắt sự kiện này là đủ.
        private void OnTransformParentChanged()
        {
            _player = null;
            _station = null;
            Transform parent = transform.parent;
            if (parent == null) return;

            _player = parent.GetComponent<PlayerActionNetworkAdapter>();
            if (_player != null) return;

            // Chỉ các station 1 ô đặt đồ theo công thức localPosition = holdPoint.localPosition ở server.
            // (TryGetComponent thay vì GetComponent + ??: trong Editor GetComponent trả "fake null" không phải null C#.)
            ICarrier carrier = null;
            if (parent.TryGetComponent(out CounterTopNetworkAdapter counter)) carrier = counter;
            else if (parent.TryGetComponent(out StoveStationNetworkAdapter stove)) carrier = stove;
            else if (parent.TryGetComponent(out IngredientCrateNetworkAdapter crate)) carrier = crate;
            else if (parent.TryGetComponent(out PanicKitchen.Stations.ChoppingBoard board)) carrier = board;
            if (carrier == null || carrier.GetHoldPoint() == null) return;
            _station = carrier;
        }

        private void LateUpdate()
        {
            if (_player != null)
            {
                Transform holdPoint = _player.GetHoldPoint();
                if (holdPoint != null) transform.SetPositionAndRotation(holdPoint.position, holdPoint.rotation);
                return;
            }

            if (_station != null)
            {
                Transform holdPoint = _station.GetHoldPoint();
                if (holdPoint == null) return;
                transform.localPosition = holdPoint.localPosition;
                transform.localRotation = Quaternion.identity;
            }
        }
    }
}
