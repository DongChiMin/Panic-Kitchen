// Thuộc Assembly: PanicKitchen.Stations
using UnityEngine;

namespace PanicKitchen.Stations
{
    /// <summary>
    /// Cho các mũi tên con trượt liên tục theo trục +Z local (về phía cửa sổ giao món), phóng to khi vào / thu nhỏ khi ra
    /// để vòng lặp liền mạch — thuần visual, chạy cục bộ trên mọi máy.
    /// </summary>
    public class ScrollingChevrons : MonoBehaviour
    {
        [Tooltip("Quãng đường mỗi mũi tên đi được trong một vòng (đơn vị local).")]
        [SerializeField] private float _length = 0.8f;
        [Tooltip("Tốc độ trượt (đơn vị local / giây).")]
        [SerializeField] private float _speed = 0.5f;

        private Transform[] _items;
        private Vector3[] _scales;

        private void Awake()
        {
            _items = new Transform[transform.childCount];
            _scales = new Vector3[_items.Length];
            for (int i = 0; i < _items.Length; i++)
            {
                _items[i] = transform.GetChild(i);
                _scales[i] = _items[i].localScale;
            }
        }

        private void Update()
        {
            for (int i = 0; i < _items.Length; i++)
            {
                float t = Mathf.Repeat(Time.time * _speed / _length + (float)i / _items.Length, 1f); // các mũi tên lệch pha đều nhau
                _items[i].localPosition = new Vector3(0f, 0f, (t - 0.5f) * _length);
                _items[i].localScale = _scales[i] * Mathf.Sin(t * Mathf.PI);
            }
        }
    }
}
