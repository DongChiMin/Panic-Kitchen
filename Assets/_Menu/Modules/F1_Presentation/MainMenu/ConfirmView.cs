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
        [Header("Kiểu tích cực (vd mời chơi tutorial): xác nhận xanh lá, hủy đỏ")]
        [SerializeField] private Sprite positiveConfirm;
        [SerializeField] private Sprite positiveConfirmPressed;
        [SerializeField] private Sprite positiveCancel;
        [SerializeField] private Sprite positiveCancelPressed;

        public Button CancelButton => cancelButton;

        private Sprite _dangerConfirm, _dangerConfirmPressed, _dangerCancel, _dangerCancelPressed;

        private void Awake()
        {
            // Kiểu mặc định = sprite đang gán trên prefab (xác nhận đỏ, hủy xanh dương).
            _dangerConfirm = Normal(confirmButton); _dangerConfirmPressed = Pressed(confirmButton);
            _dangerCancel = Normal(cancelButton); _dangerCancelPressed = Pressed(cancelButton);
            SetVisible(false);
        }

        /// <summary>true = xác nhận xanh lá + hủy đỏ; false = kiểu mặc định của prefab.</summary>
        public void SetPositiveStyle(bool positive)
        {
            Apply(confirmButton, positive ? positiveConfirm : _dangerConfirm, positive ? positiveConfirmPressed : _dangerConfirmPressed);
            Apply(cancelButton, positive ? positiveCancel : _dangerCancel, positive ? positiveCancelPressed : _dangerCancelPressed);
        }

        private static Sprite Normal(Button button) => button != null && button.image != null ? button.image.sprite : null;
        private static Sprite Pressed(Button button) => button != null ? button.spriteState.pressedSprite : null;

        private static void Apply(Button button, Sprite normal, Sprite pressed)
        {
            if (button == null || normal == null) return;
            if (button.image != null) button.image.sprite = normal;
            SpriteState state = button.spriteState;
            state.pressedSprite = pressed;
            button.spriteState = state;
        }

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
