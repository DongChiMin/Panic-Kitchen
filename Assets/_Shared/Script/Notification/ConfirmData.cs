using System;

namespace DongChiMin.Shared
{
    /// <summary>
    /// Cổng hỏi xác nhận dùng chung: <c>ConfirmData.Ask("Kick player", "Kick Bob?", () => ...)</c>.
    /// ConfirmController (khu _Menu) lắng nghe event và hiển thị popup bằng ConfirmView.
    /// </summary>
    public static class ConfirmData
    {
        public static event Action<string, string, string, Action> OnAsk;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() { OnAsk = null; _pendingCancel = null; _pendingPositive = false; }

        private static Action _pendingCancel;
        private static bool _pendingPositive;

        public static void Ask(string title, string message, Action onConfirm, string confirmLabel = "Confirm")
        {
            Ask(title, message, onConfirm, confirmLabel, null, false);
        }

        /// <summary>
        /// Như <see cref="Ask(string,string,Action,string)"/> nhưng có <paramref name="onCancel"/> chạy khi người chơi bấm nút hủy.
        /// <paramref name="positive"/> = lời mời tích cực (vd chơi tutorial): nút xác nhận xanh lá, nút hủy đỏ.
        /// Mặc định giữ kiểu cũ (xác nhận đỏ, hủy xanh dương) cho các thao tác nguy hiểm như rời game, đăng xuất.
        /// </summary>
        public static void Ask(string title, string message, Action onConfirm, string confirmLabel, Action onCancel, bool positive = false)
        {
            if (onConfirm == null) return;
            _pendingCancel = onCancel;
            _pendingPositive = positive;
            OnAsk?.Invoke(title, message, confirmLabel, onConfirm);
            _pendingCancel = null; // không có popup nào nhận → bỏ, tránh dính sang lần hỏi sau
            _pendingPositive = false;
        }

        /// <summary>ConfirmController gọi trong handler của OnAsk để lấy callback hủy của lần hỏi hiện tại.</summary>
        public static Action TakeCancelCallback()
        {
            Action cancel = _pendingCancel;
            _pendingCancel = null;
            return cancel;
        }

        /// <summary>ConfirmController gọi trong handler của OnAsk để biết lần hỏi này dùng màu tích cực hay không.</summary>
        public static bool TakePositiveStyle()
        {
            bool positive = _pendingPositive;
            _pendingPositive = false;
            return positive;
        }
    }
}
