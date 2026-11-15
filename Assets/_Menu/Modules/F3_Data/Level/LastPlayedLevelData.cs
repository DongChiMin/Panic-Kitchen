using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    /// <summary>
    /// Level chơi gần nhất của tài khoản đang đăng nhập (PlayerPrefs theo UserId) — để lobby tự chọn level
    /// (chơi dở thì chọn lại, đã qua thì chọn level kế tiếp) thay vì bắt host mở bảng chọn level mỗi lần.
    /// </summary>
    public static class LastPlayedLevelData
    {
        private const string KeyPrefix = "PK_LastPlayedLevel_";

        private static string Key => string.IsNullOrEmpty(UserSession.UserId) ? null : KeyPrefix + UserSession.UserId;

        public static string Get()
        {
            string key = Key;
            return key != null ? PlayerPrefs.GetString(key, string.Empty) : string.Empty;
        }

        public static void Set(string levelId)
        {
            string key = Key;
            if (key == null || string.IsNullOrEmpty(levelId)) return;
            PlayerPrefs.SetString(key, levelId);
            PlayerPrefs.Save();
        }
    }
}
