using UnityEngine;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>Nắp nồi đang sôi: thỉnh thoảng nảy lên lách cách và nghiêng nhẹ rồi rơi về chỗ cũ.</summary>
    public sealed class PotLidRattle : MonoBehaviour
    {
        [SerializeField] private Vector2 burstInterval = new Vector2(0.6f, 1.6f);
        [SerializeField] private float burstDuration = 0.45f;
        [SerializeField] private float lift = 0.12f;
        [SerializeField] private float tilt = 8f;
        [SerializeField] private float rattleSpeed = 28f;

        private Vector3 _basePos;
        private Quaternion _baseRot;
        private float _burstStart = -99f;
        private float _nextBurst;
        private float _seed;

        private void Awake()
        {
            _basePos = transform.localPosition;
            _baseRot = transform.localRotation;
            _seed = Random.value * 10f;
            _nextBurst = Time.time + Random.Range(burstInterval.x, burstInterval.y);
        }

        private void OnDisable()
        {
            transform.localPosition = _basePos;
            transform.localRotation = _baseRot;
        }

        private void Update()
        {
            if (Time.time >= _nextBurst)
            {
                _burstStart = Time.time;
                _nextBurst = Time.time + burstDuration + Random.Range(burstInterval.x, burstInterval.y);
            }

            float t = (Time.time - _burstStart) / burstDuration;
            if (t < 0f || t > 1f)
            {
                transform.localPosition = _basePos;
                transform.localRotation = _baseRot;
                return;
            }

            float env = Mathf.Sin(t * Mathf.PI); // lên rồi xuống
            float jitter = Mathf.Abs(Mathf.Sin((Time.time + _seed) * rattleSpeed));
            transform.localPosition = _basePos + Vector3.up * (lift * env * jitter);
            float ax = Mathf.Sin((Time.time + _seed) * rattleSpeed * 0.7f) * tilt * env;
            float az = Mathf.Cos((Time.time + _seed) * rattleSpeed * 0.9f) * tilt * env;
            transform.localRotation = _baseRot * Quaternion.Euler(ax, 0f, az);
        }
    }
}
