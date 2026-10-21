using System;
using DG.Tweening;
using UnityEngine;

namespace DongChiMin.Shared
{
    /// <summary>
    /// Reveals a large panel as one surface, then fades in selected content sections.
    /// Assign top-level sections such as the header, tabs and list container, not list items.
    /// </summary>
    [AddComponentMenu("UI/Effects/Staggered Panel Effect")]
    [RequireComponent(typeof(CanvasGroup), typeof(RectTransform))]
    public sealed class StaggeredPanelEffect : BaseUIEffect
    {
        [Header("Panel")]
        [SerializeField, Min(0f)] private float _slideDistance = 18f;
        [SerializeField] private Ease _showEase = Ease.OutCubic;
        [SerializeField] private Ease _hideEase = Ease.InCubic;

        [Header("Content Sections (Optional)")]
        [SerializeField] private CanvasGroup[] _sections = Array.Empty<CanvasGroup>();
        [SerializeField, Min(0f)] private float _sectionDelay = 0.045f;
        [SerializeField, Min(0f)] private float _sectionFadeDuration = 0.16f;

        private CanvasGroup _panelCanvas;
        private RectTransform _panelRect;
        private Vector2 _shownPosition;
        private float[] _sectionVisibleAlphas;
        private bool _initialized;

        private void Awake() => Initialize();

        private void Initialize()
        {
            if (_initialized) return;

            _panelCanvas = GetComponent<CanvasGroup>();
            _panelRect = GetComponent<RectTransform>();
            _shownPosition = _panelRect.anchoredPosition;

            _sectionVisibleAlphas = new float[_sections.Length];
            for (int i = 0; i < _sections.Length; i++)
                if (_sections[i] != null)
                    _sectionVisibleAlphas[i] = _sections[i].alpha;

            _initialized = true;
        }

        public override void Show(Action onComplete = null)
        {
            Initialize();
            DOTween.Kill(this);

            float duration = Mathf.Max(0f, _duration);
            _panelCanvas.alpha = 0f;
            _panelRect.anchoredPosition = _shownPosition + Vector2.down * _slideDistance;

            var sequence = DOTween.Sequence().SetTarget(this).SetUpdate(true).SetLink(gameObject);
            sequence.Join(DOTween.To(() => _panelCanvas.alpha, value => _panelCanvas.alpha = value, 1f, duration));
            sequence.Join(DOTween.To(() => _panelRect.anchoredPosition,
                value => _panelRect.anchoredPosition = value, _shownPosition, duration).SetEase(_showEase));

            for (int i = 0; i < _sections.Length; i++)
            {
                var section = _sections[i];
                if (section == null || section == _panelCanvas) continue;

                section.alpha = 0f;
                float fadeDuration = Mathf.Min(_sectionFadeDuration, duration);
                float delay = Mathf.Min(i * _sectionDelay, duration - fadeDuration);
                sequence.Insert(delay, DOTween.To(() => section.alpha, value => section.alpha = value,
                    _sectionVisibleAlphas[i], fadeDuration));
            }

            sequence.OnComplete(() => onComplete?.Invoke());
        }

        public override void Hide(Action onComplete = null)
        {
            Initialize();
            DOTween.Kill(this);

            float duration = Mathf.Max(0f, _duration);
            var sequence = DOTween.Sequence().SetTarget(this).SetUpdate(true).SetLink(gameObject);
            sequence.Join(DOTween.To(() => _panelCanvas.alpha, value => _panelCanvas.alpha = value, 0f, duration));
            sequence.Join(DOTween.To(() => _panelRect.anchoredPosition,
                value => _panelRect.anchoredPosition = value,
                _shownPosition + Vector2.down * _slideDistance, duration).SetEase(_hideEase));
            sequence.OnComplete(() => onComplete?.Invoke());
        }

        private void OnDisable() => DOTween.Kill(this);
    }
}
