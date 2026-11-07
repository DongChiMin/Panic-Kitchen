using UnityEngine;
using DG.Tweening;
using System;

namespace DongChiMin.Shared
{
    /// <summary>
    /// Trượt panel vào/ra từ một cạnh màn hình (vd. panel Friend trượt từ bên phải).
    /// Khoảng trượt mặc định bằng đúng kích thước panel nên panel luôn xuất phát ngoài màn hình.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SlideEffect : BaseUIEffect
    {
        public enum SlideDirection { Left, Right, Top, Bottom }

        [Header("Settings")]
        [SerializeField] private SlideDirection _direction = SlideDirection.Right;
        [Tooltip("Khoảng trượt thêm ngoài kích thước panel (px).")]
        [SerializeField] private float _extraDistance = 0f;

        [SerializeField] private Ease _showEase = Ease.OutCubic;
        [SerializeField] private Ease _hideEase = Ease.InCubic;

        private RectTransform _rectTransform;
        private Vector2 _originalPosition;
        private bool _isInitialized;

        private void Awake() => EnsureInitialized();

        private void EnsureInitialized()
        {
            if (_isInitialized) return;
            _rectTransform = GetComponent<RectTransform>();
            _originalPosition = _rectTransform.anchoredPosition;
            _isInitialized = true;
        }

        public override void Show(Action onComplete = null)
        {
            EnsureInitialized();
            DOTween.Kill(_rectTransform);

            _rectTransform.anchoredPosition = GetOffsetPosition();

            DOTween.To(() => _rectTransform.anchoredPosition, x => _rectTransform.anchoredPosition = x, _originalPosition, _duration)
                .SetTarget(_rectTransform)
                .SetEase(_showEase)
                .SetUpdate(true)
                .OnComplete(() => onComplete?.Invoke()).SetLink(gameObject);
        }

        public override void Hide(Action onComplete = null)
        {
            EnsureInitialized();
            DOTween.Kill(_rectTransform);

            DOTween.To(() => _rectTransform.anchoredPosition, x => _rectTransform.anchoredPosition = x, GetOffsetPosition(), _duration)
                .SetTarget(_rectTransform)
                .SetEase(_hideEase)
                .SetUpdate(true)
                .OnComplete(() => onComplete?.Invoke()).SetLink(gameObject);
        }

        private Vector2 GetOffsetPosition()
        {
            Vector2 size = _rectTransform.rect.size;
            Vector2 offset = _direction switch
            {
                SlideDirection.Left   => new Vector2(-(size.x + _extraDistance), 0),
                SlideDirection.Right  => new Vector2(size.x + _extraDistance, 0),
                SlideDirection.Top    => new Vector2(0, size.y + _extraDistance),
                SlideDirection.Bottom => new Vector2(0, -(size.y + _extraDistance)),
                _ => Vector2.zero
            };
            return _originalPosition + offset;
        }
    }
}
