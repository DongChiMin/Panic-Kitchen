using PanicKitchen.Feel;
using UnityEngine;
using UnityEngine.Rendering;

namespace PanicKitchen.Gameplay.Ambient
{
    /// <summary>
    /// "Giờ cao điểm" ở 20 giây cuối: đèn trong quán ngả sang cam ấm, sáng và nhấp nháy nhanh hơn, còn viền màn hình
    /// tối dần (vignette đỏ cam, profile dựng sẵn trên Volume) và đập nhẹ theo từng nhịp đếm giây ở 10 giây cuối.
    /// Không nhuộm màu cả khung hình nên món ăn và UI giữ nguyên màu. Chỉ trình diễn, chạy cục bộ.
    /// </summary>
    public class AmbientRushHour : MonoBehaviour
    {
        [SerializeField] private Volume _vignetteVolume;
        [SerializeField] private Color _rushLightColor = new Color(1f, 0.55f, 0.25f);
        [SerializeField] private float _lightBoost = 1.3f;
        [SerializeField] private float _flickerSpeedBoost = 2.2f;
        [SerializeField] private float _fadeSeconds = 3f;
        [Tooltip("Mức vignette tối thiểu giữa hai nhịp đập (phần còn lại là nhịp pulse).")]
        [SerializeField, Range(0f, 1f)] private float _restWeight = 0.6f;

        private AmbientLightFlicker[] _lights;
        private float _fade;
        private bool _active;
        private float _pulse;

        private void Awake()
        {
            _lights = GetComponentsInChildren<AmbientLightFlicker>(true);
            if (_vignetteVolume != null) _vignetteVolume.weight = 0f;
        }

        private void OnEnable() => GameFeelEvents.Raised += HandleRaised;
        private void OnDisable() => GameFeelEvents.Raised -= HandleRaised;

        private void HandleRaised(FeelEvent feelEvent, Vector3 position, int sourceId)
        {
            if (feelEvent == FeelEvent.LevelEnding) _active = true;
            else if (feelEvent == FeelEvent.TimerTick && _active) _pulse = 1f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _fade = Mathf.MoveTowards(_fade, _active ? 1f : 0f, dt / Mathf.Max(0.01f, _fadeSeconds));
            _pulse = Mathf.MoveTowards(_pulse, 0f, dt / 0.8f);

            if (_vignetteVolume != null)
                _vignetteVolume.weight = _fade * Mathf.Lerp(_restWeight, 1f, _pulse);

            foreach (AmbientLightFlicker l in _lights)
            {
                if (l == null) continue;
                l.Light.color = Color.Lerp(l.BaseColor, _rushLightColor, _fade);
                l.Boost = Mathf.Lerp(1f, _lightBoost, _fade);
                l.SpeedMultiplier = Mathf.Lerp(1f, _flickerSpeedBoost, _fade);
            }
        }
    }
}
