using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>Hàng chọn một giá trị trong danh sách: nút trái/phải + nhãn giá trị (cuộn vòng).</summary>
    public sealed class OptionSelectorView : MonoBehaviour
    {
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text valueLabel;

        private IReadOnlyList<string> _options = Array.Empty<string>();
        private int _index;

        public event Action<int> OnChanged;
        public int Index => _index;

        private void Awake()
        {
            if (prevButton != null) prevButton.onClick.AddListener(() => Step(-1));
            if (nextButton != null) nextButton.onClick.AddListener(() => Step(1));
        }

        public void SetOptions(IReadOnlyList<string> options, int selected)
        {
            _options = options ?? Array.Empty<string>();
            SetIndexWithoutNotify(selected);
        }

        public void SetIndexWithoutNotify(int index)
        {
            if (_options.Count == 0) { _index = 0; if (valueLabel != null) valueLabel.text = "-"; return; }
            _index = (index % _options.Count + _options.Count) % _options.Count;
            if (valueLabel != null) valueLabel.text = _options[_index];
        }

        private void Step(int delta)
        {
            if (_options.Count == 0) return;
            SetIndexWithoutNotify(_index + delta);
            OnChanged?.Invoke(_index);
        }
    }
}
