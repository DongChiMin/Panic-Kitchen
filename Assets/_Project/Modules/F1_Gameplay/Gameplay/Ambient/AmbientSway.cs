using UnityEngine;

namespace PanicKitchen.Gameplay.Ambient
{
    /// <summary>Đung đưa nhẹ quanh pose gốc (lá cây, cờ...): dao động vị trí và/hoặc góc xoay theo noise.</summary>
    public class AmbientSway : MonoBehaviour
    {
        [SerializeField] private Vector3 _positionAmplitude = new Vector3(0.06f, 0.02f, 0.04f);
        [Tooltip("Độ")]
        [SerializeField] private Vector3 _rotationAmplitude;
        [SerializeField] private float _speed = 0.7f;

        private Vector3 _basePosition;
        private Quaternion _baseRotation;
        private float _seed;

        public void Configure(Vector3 positionAmplitude, Vector3 rotationAmplitude, float speed)
        {
            _positionAmplitude = positionAmplitude;
            _rotationAmplitude = rotationAmplitude;
            _speed = speed;
        }

        private void Awake()
        {
            _basePosition = transform.localPosition;
            _baseRotation = transform.localRotation;
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            float t = Time.time * _speed + _seed;
            float x = Mathf.Sin(t) * 0.6f + Mathf.Sin(t * 2.3f + 1f) * 0.4f;
            float y = Mathf.Sin(t * 0.8f + 2f) * 0.6f + Mathf.Sin(t * 1.9f) * 0.4f;
            float z = Mathf.Sin(t * 1.1f + 4f) * 0.6f + Mathf.Sin(t * 2.7f + 3f) * 0.4f;
            transform.localPosition = _basePosition + Vector3.Scale(_positionAmplitude, new Vector3(x, y, z));
            transform.localRotation = _baseRotation * Quaternion.Euler(Vector3.Scale(_rotationAmplitude, new Vector3(x, y, z)));
        }
    }
}
