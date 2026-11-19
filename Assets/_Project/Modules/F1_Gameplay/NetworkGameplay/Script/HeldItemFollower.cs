using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Gắn lên Plate / Pot / Ingredient. Khi đồ đang nằm dưới một Player (được cầm), ép nó bám đúng HoldPoint
    /// ở LateUpdate. NetworkTransform của item nội suy độc lập với NetworkTransform của Player nên đồ cầm trên tay
    /// bị rung/nhảy; bám theo bản đã nội suy của Player thì hết lệch nhịp. Không đụng gì khi đồ không ở trên tay.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class HeldItemFollower : MonoBehaviour
    {
        private PlayerActionNetworkAdapter _carrier;

        // NGO reparent item dưới NetworkObject của Player khi cầm và gỡ ra khi thả → bắt sự kiện này là đủ.
        private void OnTransformParentChanged()
        {
            _carrier = transform.parent != null ? transform.parent.GetComponent<PlayerActionNetworkAdapter>() : null;
        }

        private void LateUpdate()
        {
            if (_carrier == null) return;
            Transform holdPoint = _carrier.GetHoldPoint();
            if (holdPoint != null) transform.SetPositionAndRotation(holdPoint.position, holdPoint.rotation);
        }
    }
}
