using UnityEngine;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>
    /// Logo game: nảy vào mỗi lần hiện (overshoot), sau đó "thở" và lắc nhẹ theo chu kỳ.
    /// Chỉ chỉnh scale/rotation của chính RectTransform, vị trí/kích thước để trên scene.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class LogoIdleEffect : MonoBehaviour
    {
        [SerializeField] private float popDuration = 0.55f;
        [SerializeField] private float popDelay = 0.05f;
        [SerializeField] private float breatheAmount = 0.03f;
        [SerializeField] private float breatheSpeed = 2f;
        [SerializeField] private float wobbleAngle = 2.5f;
        [SerializeField] private float wobbleSpeed = 1.3f;

        private RectTransform _rect;
        private float _startTime;

        private void Awake()
        {
            _rect = (RectTransform)transform;
        }

        private void OnEnable()
        {
            _startTime = Time.unscaledTime + popDelay;
            _rect.localScale = Vector3.zero;
        }

        private void OnDisable()
        {
            _rect.localScale = Vector3.one;
            _rect.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            float t = Time.unscaledTime - _startTime;
            if (t < 0f) { _rect.localScale = Vector3.zero; return; }

            float pop = t < popDuration ? EaseOutBack(t / popDuration) : 1f;
            float breathe = 1f + Mathf.Sin(t * breatheSpeed * Mathf.PI) * breatheAmount;
            _rect.localScale = Vector3.one * (pop * breathe);
            _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * wobbleSpeed * Mathf.PI) * wobbleAngle);
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float k = x - 1f;
            return 1f + c3 * k * k * k + c1 * k * k;
        }
    }
}
