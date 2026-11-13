using UnityEngine;

namespace PanicKitchen.Gameplay.Ambient
{
    /// <summary>Đèn nhấp nháy nhẹ (đèn trần, vầng sáng cửa sổ): cường độ dao động quanh giá trị đặt sẵn trên Light.</summary>
    [RequireComponent(typeof(Light))]
    public class AmbientLightFlicker : MonoBehaviour
    {
        [Tooltip("Biên độ tương đối quanh cường độ gốc (0.08 = ±8%).")]
        [SerializeField, Range(0f, 0.5f)] private float _amplitude = 0.08f;
        [SerializeField] private float _speed = 1.3f;

        private Light _light;
        private float _baseIntensity;
        private float _seed;

        /// <summary>Hệ số nhân cường độ / tốc độ — <see cref="AmbientRushHour"/> chỉnh ở những giây cuối.</summary>
        public float Boost { get; set; } = 1f;
        public float SpeedMultiplier { get; set; } = 1f;
        public Light Light => _light != null ? _light : (_light = GetComponent<Light>());
        public Color BaseColor { get; private set; }

        private void Awake()
        {
            _baseIntensity = Light.intensity;
            BaseColor = Light.color;
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            float t = Time.time * _speed * SpeedMultiplier + _seed;
            float noise = Mathf.PerlinNoise(t, _seed) * 2f - 1f;
            _light.intensity = _baseIntensity * Boost * (1f + noise * _amplitude);
        }
    }
}
