using UnityEngine;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>
    /// Đèn thả đung đưa nhẹ quanh điểm treo (pivot = object này, đặt ở trần; dây + chụp đèn là con nằm bên dưới).
    /// Hai trục lệch pha nhau nên quỹ đạo là hình elip nhỏ, mỗi đèn lệch pha ngẫu nhiên để không lắc đồng loạt.
    /// </summary>
    public sealed class PendantSway : MonoBehaviour
    {
        [SerializeField] private float angle = 2.5f;   // độ
        [SerializeField] private float period = 3.2f;  // giây / chu kỳ

        private Quaternion _baseRot;
        private float _phase;

        private void Awake()
        {
            _baseRot = transform.localRotation;
            _phase = Random.value * Mathf.PI * 2f;
        }

        private void OnDisable()
        {
            transform.localRotation = _baseRot;
        }

        private void Update()
        {
            float t = Time.time * Mathf.PI * 2f / Mathf.Max(0.1f, period) + _phase;
            transform.localRotation = _baseRot * Quaternion.Euler(Mathf.Sin(t) * angle, 0f, Mathf.Sin(t * 0.73f + 1.3f) * angle * 0.6f);
        }
    }
}
