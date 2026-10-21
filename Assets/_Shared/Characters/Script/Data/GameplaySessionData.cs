namespace DongChiMin.Shared
{
    /// <summary>
    /// Dữ liệu được giữ lại khi chuyển từ Lobby sang Gameplay.
    /// </summary>
    public static class GameplaySessionData
    {
        public static string SelectedLevelName { get; private set; } = "Level 1";

        public static void SetSelectedLevel(string levelName)
        {
            SelectedLevelName = string.IsNullOrWhiteSpace(levelName) ? "Level 1" : levelName;
        }

        public static void Clear()
        {
            SelectedLevelName = "Level 1";
        }
    }
}
