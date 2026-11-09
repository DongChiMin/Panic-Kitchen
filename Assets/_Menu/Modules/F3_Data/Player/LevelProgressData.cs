using System;
using System.Collections.Generic;

namespace PanicKitchen.Menu.Data
{
    /// <summary>Sao tốt nhất của người chơi hiện tại theo từng level (key = LevelSO.ID = Stage.Id trên backend).</summary>
    public static class LevelProgressData
    {
        private static readonly Dictionary<string, int> BestStars = new Dictionary<string, int>();

        /// <summary>Bắn khi dữ liệu sao đổi (tải profile xong / vừa chơi xong một level).</summary>
        public static event Action OnChanged;

        public static int GetStars(string levelId) =>
            !string.IsNullOrEmpty(levelId) && BestStars.TryGetValue(levelId, out int stars) ? stars : 0;

        public static void SetFromProfile(UserProgressDto[] progresses)
        {
            BestStars.Clear();
            if (progresses != null)
                foreach (UserProgressDto p in progresses) Record(p.StageId, p.StarCollected, notify: false);
            OnChanged?.Invoke();
        }

        public static void Record(string levelId, int stars, bool notify = true)
        {
            if (string.IsNullOrEmpty(levelId)) return;
            if (!BestStars.TryGetValue(levelId, out int best) || stars > best) BestStars[levelId] = stars;
            if (notify) OnChanged?.Invoke();
        }

        public static void Clear()
        {
            BestStars.Clear();
            OnChanged?.Invoke();
        }
    }
}
