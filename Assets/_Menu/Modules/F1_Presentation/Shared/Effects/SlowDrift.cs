using UnityEngine;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>Trôi chậm theo một hướng và quay vòng trong khoảng [minX, maxX] (mây ngoài cửa sổ menu).</summary>
    public sealed class SlowDrift : MonoBehaviour
    {
        [SerializeField] private Vector3 velocity = new Vector3(0.8f, 0f, 0f);
        [SerializeField] private float minX = -60f;
        [SerializeField] private float maxX = 80f;
        [SerializeField] private float bobAmount = 0.3f;
        [SerializeField] private float bobSpeed = 0.2f;

        private float _baseY;
        private float _seed;

        private void Awake()
        {
            _baseY = transform.position.y;
            _seed = Random.value * 10f;
        }

        private void Update()
        {
            Vector3 p = transform.position + velocity * Time.deltaTime;
            if (p.x > maxX) p.x = minX;
            else if (p.x < minX) p.x = maxX;
            p.y = _baseY + Mathf.Sin((Time.time + _seed) * bobSpeed * Mathf.PI * 2f) * bobAmount;
            transform.position = p;
        }
    }
}
