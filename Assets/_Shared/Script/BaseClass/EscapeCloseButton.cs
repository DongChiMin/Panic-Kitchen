using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DongChiMin.Shared
{
    /// <summary>
    /// Đặt lên nút đóng/quay lại của một panel: bấm Esc sẽ "click" nút đó.
    /// Nhiều nút cùng hiện thì chọn priority cao nhất, cùng priority thì nút mới hiện sau cùng (popup trên cùng).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class EscapeCloseButton : MonoBehaviour
    {
        [Tooltip("Popup = 10; nút dự phòng ở màn chính (thoát game, quay lại) = 0.")]
        [SerializeField] private int priority = 10;

        private static readonly List<EscapeCloseButton> Active = new();
        private static int _sequence;
        private static int _handledFrame = -1;
        private static float _lastHandledTime = -10f;
        private const float MinInterval = 0.35f; // tránh bấm lại khi popup còn đang chạy hiệu ứng đóng

        private Button _button;
        private int _shownOrder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() { Active.Clear(); _sequence = 0; _handledFrame = -1; _lastHandledTime = -10f; }

        /// <summary>Có popup nào đang hiện với priority cao hơn <paramref name="priority"/> không (để Esc không đóng nhầm lớp dưới).</summary>
        public static bool HasUsableAbove(int priority)
        {
            foreach (var candidate in Active)
                if (candidate.priority > priority && candidate.IsUsable()) return true;
            return false;
        }

        private void Awake() => _button = GetComponent<Button>();

        private void OnEnable() { _shownOrder = ++_sequence; Active.Add(this); }

        private void OnDisable() => Active.Remove(this);

        private void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current; // project chỉ bật Input System, không dùng UnityEngine.Input
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame || _handledFrame == Time.frameCount) return;
            _handledFrame = Time.frameCount; // chỉ một instance xử lý mỗi lần bấm
            if (Time.unscaledTime - _lastHandledTime < MinInterval) return;

            EscapeCloseButton top = null;
            foreach (var candidate in Active)
            {
                if (!candidate.IsUsable()) continue;
                if (top == null || candidate.priority > top.priority ||
                    (candidate.priority == top.priority && candidate._shownOrder > top._shownOrder))
                    top = candidate;
            }

            if (top == null) return;
            _lastHandledTime = Time.unscaledTime;
            top._button.onClick.Invoke();
        }

        // Canvas bị tắt (ví dụ đang loading) hoặc nút không bấm được thì bỏ qua.
        // IsInteractable() tính cả CanvasGroup cha: popup ẩn bằng CanvasGroup (như ConfirmPanel) không được chặn Esc của popup khác.
        private bool IsUsable()
        {
            if (!_button.IsInteractable()) return false;
            foreach (var group in _button.GetComponentsInParent<CanvasGroup>())
                if (group.alpha < 0.01f) return false; // đang trong suốt = không nhìn thấy
            var canvas = _button.GetComponentInParent<Canvas>();
            return canvas == null || canvas.rootCanvas.enabled;
        }
    }
}
