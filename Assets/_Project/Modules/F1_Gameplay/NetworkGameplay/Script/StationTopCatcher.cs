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

        [Tooltip("Chu kỳ quét chủ động (giây). OnTriggerStay không được gọi khi Rigidbody đã ngủ → đồ ném nằm yên trên station bị kẹt.")]
        [SerializeField] private float _pollInterval = 0.25f;

        private static readonly Collider[] OverlapBuffer = new Collider[16];
        private float _nextPollTime;

        private void OnTriggerEnter(Collider other) => TryHandle(other);

        private void OnTriggerStay(Collider other) => TryHandle(other);

        // Quét dự phòng: bắt cả đồ đã "ngủ" (sleeping Rigidbody không còn sinh sự kiện trigger).
        private void FixedUpdate()
        {
            if (_carrier == null || _zone == null || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            if (Time.time < _nextPollTime) return;
            _nextPollTime = Time.time + _pollInterval;

            Bounds bounds = _zone.bounds;
            int count = Physics.OverlapBoxNonAlloc(bounds.center, bounds.extents, OverlapBuffer, Quaternion.identity,
                ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = OverlapBuffer[i];
                OverlapBuffer[i] = null;
                if (other != null && other.attachedRigidbody != null) TryHandle(other);
            }
        }

        private void TryHandle(Collider other)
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
