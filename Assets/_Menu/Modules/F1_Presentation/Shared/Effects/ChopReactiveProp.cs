using System;
using UnityEngine;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>Kênh báo "dao vừa chạm thớt" ở menu (vị trí thớt) — chef phát, đồ vật trên bàn nghe.</summary>
    public static class ChopImpactEvents
    {
        public static event Action<Vector3> Impact;
        public static void Raise(Vector3 position) => Impact?.Invoke(position);
    }

    /// <summary>
    /// Đồ vật trên bàn bếp nảy nhẹ + lắc nghiêng mỗi lần dao chạm thớt; càng gần thớt nảy càng cao, xa quá thì đứng yên.
    /// Không squash/stretch. Chỉ đổi localPosition/localRotation quanh tư thế gốc rồi trả về đúng chỗ.
    /// </summary>
    public sealed class ChopReactiveProp : MonoBehaviour
    {
        [SerializeField] private float maxHop = 0.22f;
        [SerializeField] private float maxTilt = 9f;
        [SerializeField] private float radius = 4f;
        [SerializeField] private float duration = 0.3f;

        private Vector3 _basePos;
        private Quaternion _baseRot;
        private float _start = -99f;
        private float _hop;
        private Vector3 _tiltAxis;
        private float _tilt;

        private void Awake()
        {
            _basePos = transform.localPosition;
            _baseRot = transform.localRotation;
        }

        private void OnEnable() => ChopImpactEvents.Impact += HandleImpact;

        private void OnDisable()
        {
            ChopImpactEvents.Impact -= HandleImpact;
            transform.localPosition = _basePos;
            transform.localRotation = _baseRot;
        }

        private void HandleImpact(Vector3 position)
        {
            Vector3 d = transform.position - position;
            d.y = 0f;
            float strength = 1f - d.magnitude / Mathf.Max(0.01f, radius);
            if (strength <= 0f) return;
            strength *= strength; // gần thớt mạnh hẳn, xa tắt nhanh
            _hop = maxHop * strength * UnityEngine.Random.Range(0.7f, 1.2f);
            _tilt = maxTilt * strength * UnityEngine.Random.Range(0.6f, 1.2f);
            Vector2 r = UnityEngine.Random.insideUnitCircle.normalized;
            _tiltAxis = new Vector3(r.x, 0f, r.y);
            _start = Time.time;
        }

        private void Update()
        {
            float k = (Time.time - _start) / duration;
            if (k < 0f || k > 1f)
            {
                if (k > 1f && k < 1.5f) { transform.localPosition = _basePos; transform.localRotation = _baseRot; }
                return;
            }
            float up = 4f * k * (1f - k) * _hop;                                // nảy lên rồi rơi về
            float wobble = Mathf.Sin(k * Mathf.PI * 3f) * (1f - k) * _tilt;    // lắc rồi tắt dần
            transform.localPosition = _basePos + Vector3.up * up;
            transform.localRotation = Quaternion.AngleAxis(wobble, _tiltAxis) * _baseRot;
        }
    }
}
