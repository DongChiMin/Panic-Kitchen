using PanicKitchen.Feel;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Core
{
    /// <summary>
    /// Âm click cho một Button (không có âm rê chuột). Nút nền toàn màn hình / nút trong suốt (click ra ngoài panel) không phát âm. Do <see cref="UiSfxPlayer"/> tự gắn vào mọi Button.
    /// Loại âm chọn theo tên + chữ của nút: back/close/cancel → Back; leave/return/start → ConfirmImportant;
    /// còn lại → Click. Dùng chung cho menu và Gameplay (tạm dừng, tổng kết, đổi level…).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiButtonSound : MonoBehaviour
    {
        private static readonly string[] BackWords = { "back", "close", "cancel", "exit", "quay lại", "đóng", "hủy" };
        private static readonly string[] ImportantWords = { "leave", "return", "start", "rời", "bắt đầu" };

        private Button _button;
        private UiSfx _clickSfx = UiSfx.Click;
        private bool _important;
        private bool _silent;

        private void Awake()
        {
            _button = GetComponent<Button>();
            string label = gameObject.name.ToLowerInvariant();
            TMP_Text text = GetComponentInChildren<TMP_Text>(true);
            if (text != null) label += " " + text.text.ToLowerInvariant();

            // Nền panel (click ra ngoài để đóng) = nút trong suốt: tên "background" hoặc không sprite và không chữ
            _silent = gameObject.name.ToLowerInvariant() == "background"
                || (_button != null && _button.image != null && _button.image.sprite == null && text == null);

            // PlainClickSound = nút chỉ mở hộp xác nhận → luôn click thường, kèn để dành cho nút xác nhận
            if (GetComponent<PlainClickSound>() != null) return;

            if (Matches(label, ImportantWords)) { _clickSfx = UiSfx.ConfirmImportant; _important = true; }
            else if (Matches(label, BackWords)) _clickSfx = UiSfx.Back;
        }

        private void OnEnable()
        {
            if (_button != null) _button.onClick.AddListener(HandleClick);
        }

        private void OnDisable()
        {
            if (_button != null) _button.onClick.RemoveListener(HandleClick);
        }

        private void HandleClick()
        {
            if (_silent) return;
            UiSfxEvents.Play(_clickSfx);
        }

        private static bool Matches(string label, string[] words)
        {
            foreach (string word in words)
                if (label.Contains(word)) return true;
            return false;
        }
    }
}
