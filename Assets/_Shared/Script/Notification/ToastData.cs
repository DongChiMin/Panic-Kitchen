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

        public static void Show(string message, ToastType type = ToastType.Info)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            OnToast?.Invoke(message, type);
        }

        public static void Success(string message) => Show(message, ToastType.Success);
        public static void Error(string message) => Show(message, ToastType.Error);
    }
}
