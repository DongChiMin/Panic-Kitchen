using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    /// <summary>
    /// Cờ "tài khoản này đã được hỏi có muốn chơi tutorial chưa" (PlayerPrefs, theo UserId).
    /// Popup chỉ hiện đúng một lần ở lần đầu bấm Create / Join Lobby, dù người chơi chọn gì.
    /// </summary>
    public static class TutorialPromptData
    {
        /// <summary>ID của <c>Level_Tutorial</c> trong LevelDatabase.</summary>
        public const string TutorialLevelId = "tutorial";

        private static string Key => $"TutorialPrompted_{UserSession.UserId}";

        public static bool HasBeenPrompted => PlayerPrefs.GetInt(Key, 0) == 1;

        public static void MarkPrompted()
        {
            PlayerPrefs.SetInt(Key, 1);
            PlayerPrefs.Save();
        }
    }
}
