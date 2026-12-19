using PanicKitchen.Feel;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Core
{
    /// <summary>
    /// Âm click / rê chuột cho một Button. Do <see cref="UiSfxPlayer"/> tự gắn vào mọi Button.
    /// Loại âm chọn theo tên + chữ của nút: back/close/cancel → Back; leave/return/start → ConfirmImportant;
    /// còn lại → Click. Trong scene Gameplay chỉ nút "quan trọng" và Retry/Next có tiếng (HUD/tạm dừng không âm).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiButtonSound : MonoBehaviour, IPointerEnterHandler
    {
        private const string GameplayScene = "Gameplay";

        private static readonly string[] BackWords = { "back", "close", "cancel", "exit", "quay lại", "đóng", "hủy" };
        private static readonly string[] GameplayClickWords = { "retry", "next", "thử lại", "tiếp" };
        private static readonly string[] ImportantWords = { "leave", "return", "start", "rời", "bắt đầu" };

        private Button _button;
        private UiSfx _clickSfx = UiSfx.Click;
        private bool _important;
        private bool _clickInGameplay;

        private void Awake()
        {
            _button = GetComponent<Button>();
            string label = gameObject.name.ToLowerInvariant();
            TMP_Text text = GetComponentInChildren<TMP_Text>(true);
            if (text != null) label += " " + text.text.ToLowerInvariant();

            if (Matches(label, ImportantWords)) { _clickSfx = UiSfx.ConfirmImportant; _important = true; }
            else if (Matches(label, BackWords)) _clickSfx = UiSfx.Back;
            _clickInGameplay = Matches(label, GameplayClickWords);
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
            if (!AllowedHere()) return;
            UiSfxEvents.Play(_clickSfx);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_button == null || !_button.interactable || !AllowedHere()) return;
            UiSfxEvents.Play(UiSfx.Hover);
        }

        private bool AllowedHere() => _important || _clickInGameplay || SceneManager.GetActiveScene().name != GameplayScene;

        private static bool Matches(string label, string[] words)
        {
            foreach (string word in words)
                if (label.Contains(word)) return true;
            return false;
        }
    }
}
