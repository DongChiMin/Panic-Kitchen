using PanicKitchen.Core;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Gắn lên child có Collider (IsTrigger) phủ mặt trên Station.
    /// Holdable tự do rơi/bay vào vùng này: Station nhận được thì nhận luôn, không thì đẩy văng ra ngoài.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class StationTopCatcher : MonoBehaviour
    {
        [SerializeField] private float _rejectSpeed = 3f;
        [SerializeField] private float _rejectUpSpeed = 1.5f;

        private ICarrier _carrier;
        private Collider _zone;

        private void Awake()
        {
            _carrier = GetComponentInParent<ICarrier>();
            _zone = GetComponent<Collider>();
        }

        private void OnTriggerEnter(Collider other) => TryReceive(other, rejectIfIncompatible: true);

        private void OnTriggerStay(Collider other) => TryReceive(other, rejectIfIncompatible: false);

        private void TryReceive(Collider other, bool rejectIfIncompatible)
        {
            if (_carrier == null || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

            Rigidbody body = other.attachedRigidbody;
            if (body == null || body.isKinematic || !body.TryGetComponent(out IHoldable holdable)) return;
            if (holdable.IsPickedUp || !body.TryGetComponent(out NetworkObject item) || !item.IsSpawned) return;

            if (_carrier.CanCarry(holdable))
            {
                // Giống nhánh player đặt đồ lên carrier: carrier nhận trước, rồi item đổi trạng thái đã được nhặt
                _carrier.Server_CarryItem(holdable);
                // Nồi rơi cạnh trạm đang có đĩa: món được trút ra đĩa nhưng trạm KHÔNG giữ cái nồi. Đánh dấu nồi "đã được nhặt"
                // ở đây sẽ tắt collider của nó mãi mãi → nồi kẹt, không ai tương tác được. Đẩy nồi (đã rỗng) ra ngoài như vật bị từ chối.
                bool pouredOnly = holdable is PotNetworkAdapter && !ReferenceEquals(_carrier.CarryingItem, holdable);
                if (!pouredOnly)
                {
                    // A pot, plate or bin can consume the ingredient and return it to the pool.
                    if (item.IsSpawned) holdable.Server_OnPickedUp(_carrier);
                    return;
                }
            }
            else if (!rejectIfIncompatible) return;

            // A single impulse lets collision response and gravity move the item out of the zone.
            Vector3 away = other.bounds.center - _zone.bounds.center;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) away = transform.forward;
            body.linearVelocity = away.normalized * _rejectSpeed + Vector3.up * _rejectUpSpeed;
        }
    }
}
