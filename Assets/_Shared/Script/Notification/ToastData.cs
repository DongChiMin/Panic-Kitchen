using System;
using UnityEngine;

namespace DongChiMin.Shared
{
    public enum ToastType { Info, Success, Error }

    /// <summary>
    /// Cổng gọi toast dùng chung: bất kỳ module nào cũng gọi <c>ToastData.Show("...")</c>.
    /// ToastController (khu _Menu) lắng nghe event và hiển thị bằng ToastView.
    /// </summary>
    public static class ToastData
    {
        public static event Action<string, ToastType> OnToast;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => OnToast = null;

        /// <summary>true trong lúc đang bắn toast không muốn phát tiếng toast (xem <see cref="Show(string,ToastType,bool)"/>). Lớp âm thanh UI đọc cờ này.</summary>
        public static bool SuppressSound { get; private set; }

        public static void Show(string message, ToastType type = ToastType.Info)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            OnToast?.Invoke(message, type);
        }

        /// <summary>Như Show nhưng <paramref name="playSound"/> = false thì toast hiện bình thường mà không có tiếng toast (vd hành động đã có tiếng nút bấm).</summary>
        public static void Show(string message, ToastType type, bool playSound)
        {
            SuppressSound = !playSound;
            try { Show(message, type); }
            finally { SuppressSound = false; }
        }

        public static void Success(string message) => Show(message, ToastType.Success);
        public static void Success(string message, bool playSound) => Show(message, ToastType.Success, playSound);
        public static void Error(string message) => Show(message, ToastType.Error);
    }
}
