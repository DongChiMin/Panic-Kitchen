namespace PanicKitchen.Menu.Data
{
    /// <summary>
    /// Cờ "mở khóa mọi level (DEBUG)" dùng chung: nút UNLOCK ALL (DEBUG) trong Level Select và tab System của Cheat Panel
    /// cùng đọc/ghi cờ này. Chỉ nằm trong RAM (không lưu), mặc định tắt nên release build không bị ảnh hưởng.
    /// </summary>
    public static class DebugUnlockState
    {
        private static bool _unlockAll;

        public static bool UnlockAll
        {
            get => _unlockAll;
            set => _unlockAll = value;
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => _unlockAll = false;
    }
}
