using UnityEngine;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>Đèn nhấp nháy nhẹ như ánh lửa (lò nướng, bếp) — cường độ dao động theo Perlin noise.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightFlicker : MonoBehaviour
    {
        [SerializeField] private float minIntensity = 1.2f;
        [SerializeField] private float maxIntensity = 2.4f;
        [SerializeField] private float speed = 3f;

        private Light _light;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(_seed, Time.time * speed);
            _light.intensity = Mathf.Lerp(minIntensity, maxIntensity, n);
        }
    }
}
