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

        private void OnTriggerStay(Collider other)
        {
            if (_carrier == null || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

            if (!other.attachedRigidbody || !other.attachedRigidbody.TryGetComponent(out IHoldable holdable)) return;
            if (holdable.IsPickedUp || other.attachedRigidbody.isKinematic) return;

            if (_carrier.CanCarry(holdable))
            {
                // Giống nhánh player đặt đồ lên carrier: carrier nhận trước, rồi item đổi trạng thái đã được nhặt
                _carrier.Server_CarryItem(holdable);
                holdable.Server_OnPickedUp(_carrier);
                return;
            }

            Vector3 away = other.attachedRigidbody.position - _zone.bounds.center;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) away = transform.forward;
            other.attachedRigidbody.linearVelocity = away.normalized * _rejectSpeed + Vector3.up * _rejectUpSpeed;
        }
    }
}
