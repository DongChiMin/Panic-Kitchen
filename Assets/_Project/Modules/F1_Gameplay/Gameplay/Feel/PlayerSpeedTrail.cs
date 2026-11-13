using UnityEngine;

namespace PanicKitchen.Gameplay.Feel
{
    /// <summary>
    /// Vệt trail + bụi khi nhân vật chạy rất nhanh (dash). Đo tốc độ bằng độ dời vị trí mỗi frame nên chạy đúng trên
    /// mọi máy (client không có Rigidbody điều khiển). Trail / particle dựng sẵn trên prefab.
    /// </summary>
    public class PlayerSpeedTrail : MonoBehaviour
    {
        [SerializeField] private TrailRenderer _trail;
        [SerializeField] private ParticleSystem _dust;
        [Tooltip("Vượt tốc độ này (m/s) thì coi là đang lao nhanh. Chạy thường ≈ 8, dash ≈ 20.")]
        [SerializeField] private float _fastSpeed = 13f;

        private Vector3 _last;
        private bool _fast;

        private void OnEnable()
        {
            _last = transform.position;
            if (_trail != null) { _trail.Clear(); _trail.emitting = false; }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 delta = transform.position - _last;
            delta.y = 0f;
            _last = transform.position;
            bool fast = delta.magnitude / dt >= _fastSpeed && delta.magnitude < 3f; // bỏ qua dịch chuyển tức thời (spawn)

            if (fast == _fast) return;
            _fast = fast;

            if (_trail != null) _trail.emitting = fast;
            if (_dust != null)
            {
                if (fast) _dust.Play();
                else _dust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
