using DG.Tweening;
using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>Hiển thị một toast ngắn (fade + trượt lên), tự ẩn sau <see cref="holdSeconds"/>.</summary>
    public sealed class ToastView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform body;
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text message;
        [Tooltip("Thời gian giữ tối thiểu; câu dài được cộng thêm secondsPerCharacter cho mỗi ký tự, tối đa maxHoldSeconds.")]
        [SerializeField] private float holdSeconds = 1.8f;
        [SerializeField] private float secondsPerCharacter = 0.05f;
        [SerializeField] private float maxHoldSeconds = 6f;
        [SerializeField] private float slideDistance = 30f;
        [SerializeField] private Color infoColor = new(0.46f, 0.32f, 0.23f, 1f);
        [SerializeField] private Color successColor = new(0.30f, 0.62f, 0.18f, 1f);
        [SerializeField] private Color errorColor = new(0.80f, 0.22f, 0.18f, 1f);

        private Sequence _sequence;
        private Vector2 _restPosition;
        private bool _hasRestPosition;

        private void Awake()
        {
            if (body != null)
            {
                _restPosition = body.anchoredPosition;
                _hasRestPosition = true;
            }
            if (group != null)
            {
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
            }
        }

        public void Show(string text, ToastType type)
        {
            if (group == null || body == null) return;
            if (!_hasRestPosition) { _restPosition = body.anchoredPosition; _hasRestPosition = true; }

            _sequence?.Kill();
            if (message != null) message.text = text;
            if (background != null)
                background.color = type == ToastType.Success ? successColor : type == ToastType.Error ? errorColor : infoColor;

            group.alpha = 0f;
            body.anchoredPosition = _restPosition - new Vector2(0f, slideDistance);
            _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Append(group.DOFade(1f, 0.18f))
                .Join(body.DOAnchorPos(_restPosition, 0.22f).SetEase(Ease.OutBack))
                .AppendInterval(Mathf.Min(holdSeconds + (text?.Length ?? 0) * secondsPerCharacter, maxHoldSeconds))
                .Append(group.DOFade(0f, 0.3f));
        }
    }
}
