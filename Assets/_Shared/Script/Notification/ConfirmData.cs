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
        private static void ResetStaticState() => OnAsk = null;

        public static void Ask(string title, string message, Action onConfirm, string confirmLabel = "Confirm")
        {
            if (onConfirm == null) return;
            OnAsk?.Invoke(title, message, confirmLabel, onConfirm);
        }
    }
}
