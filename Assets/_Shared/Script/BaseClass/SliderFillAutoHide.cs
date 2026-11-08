using UnityEngine;
using UnityEngine.UI;

namespace DongChiMin.Shared
{
    /// <summary>Ẩn Fill khi Slider về 0 (sprite Sliced luôn rộng tối thiểu bằng border nên vẫn lòi một mẩu).</summary>
    [RequireComponent(typeof(Slider))]
    public sealed class SliderFillAutoHide : MonoBehaviour
    {
        private Slider _slider;

        private void Awake() => _slider = GetComponent<Slider>();

        private void OnEnable()
        {
            _slider.onValueChanged.AddListener(Refresh);
            Refresh(_slider.value);
        }

        private void OnDisable() => _slider.onValueChanged.RemoveListener(Refresh);

        private void Refresh(float value)
        {
            if (_slider.fillRect == null) return;
            var fill = _slider.fillRect.GetComponent<Graphic>();
            if (fill != null) fill.enabled = value > _slider.minValue + 0.0001f;
        }
    }
}
