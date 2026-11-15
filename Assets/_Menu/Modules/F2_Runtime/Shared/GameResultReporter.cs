using PanicKitchen.Item;
using PanicKitchen.Menu.Data;
using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.Menu.Core
{
    /// <summary>
    /// Cuối level: mỗi máy gửi kết quả của chính tài khoản đang đăng nhập lên backend (POST api/game/result).
    /// Profile / Level list / Leaderboard luôn đọc lại từ API khi mở nên tự thấy số liệu mới.
    /// Static + RuntimeInitializeOnLoad để không cần đặt object nào vào scene Gameplay.
    /// </summary>
    internal static class GameResultReporter
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            LevelSummaryController.OnSummaryReceived -= Report;
            LevelSummaryController.OnSummaryReceived += Report;
        }

        private static async void Report(LevelSummaryResult result)
        {
            LevelSO level = GameplayLevelSelection.Resolve(null);
            if (level == null || level.isDebug || string.IsNullOrEmpty(level.ID)) return;
            if (!UserSession.IsLoggedIn || string.IsNullOrEmpty(UserSession.UserId)) return;
            LastPlayedLevelData.Set(level.ID); // cả khi đổi level trong ván (Next/Select Level) — lobby tự chọn theo level này

            int[] starReq = level.GetStarThresholds(SessionPlayerCount.Current); // mốc đã nhân theo số người của ván
            var response = await GameResultClient.SubmitAsync(new GameResultRequestDto
            {
                UserId = UserSession.UserId,
                StageId = level.ID,
                Score = result.Total,
                StarCollected = Mathf.Clamp(result.StarCount, 0, 3),
                PlayTime = Mathf.RoundToInt(level.levelDuration),
                StageOrder = level.isTutorial ? 0 : Mathf.Max(1, level.unlockOrder),
                Star1Req = starReq[0],
                Star2Req = starReq[1],
                Star3Req = starReq[2],
            });

            if (response != null)
                LevelProgressData.Record(level.ID, Mathf.Clamp(result.StarCount, 0, 3));
            if (response != null)
                Debug.Log($"[GameResultReporter] Saved {level.ID}: {result.StarCount}★ {result.Total} pts → stars {response.totalStars}, maxStage {response.maxStage}");
        }
    }
}
