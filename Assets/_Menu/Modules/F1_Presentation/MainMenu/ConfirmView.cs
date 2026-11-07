using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>Popup xác nhận Yes/No (dim + card pop). Logic nằm ở ConfirmController.</summary>
    public sealed class ConfirmView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform card;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text message;
        [SerializeField] private TMP_Text confirmLabel;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        public Button ConfirmButton => confirmButton;
        public Button CancelButton => cancelButton;

        private void Awake() => SetVisible(false);

        public void Show(string titleText, string messageText, string confirmText)
        {
            if (title != null) title.text = titleText;
            if (message != null) message.text = messageText;
            if (confirmLabel != null) confirmLabel.text = confirmText;
            SetVisible(true);
            if (card == null) return;
            DOTween.Kill(card);
            card.localScale = Vector3.one * 0.85f;
            card.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetTarget(card).SetLink(gameObject);
            group.alpha = 0f;
            group.DOFade(1f, 0.15f).SetUpdate(true).SetLink(gameObject);
        }

        public void Hide() => SetVisible(false);

        private void SetVisible(bool visible)
        {
            if (group == null) return;
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            group.interactable = visible;
        }
    }
}
