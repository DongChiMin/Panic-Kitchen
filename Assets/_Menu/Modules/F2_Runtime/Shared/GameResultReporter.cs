using System;
using PanicKitchen.Item;
using PanicKitchen.Menu.Data;
using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.Menu.Core
{
    /// <summary>
    /// Cuối level: mỗi máy xếp kết quả của chính tài khoản đang đăng nhập vào PendingGameResults rồi gửi lên backend.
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

        private static int _reportedRunId = -1;

        private static async void Report(LevelSummaryResult result)
        {
            // Một lượt chơi chỉ báo kết quả một lần, dù sự kiện tổng kết bị phát nhiều lần.
            if (_reportedRunId == LevelEndController.RunId) return;
            LevelSO level = GameplayLevelSelection.Resolve(null);
            if (level == null || level.isDebug || string.IsNullOrEmpty(level.ID)) return;
            if (DongChiMin.Shared.GameplaySessionData.IsSolo) return; // tutorial offline: không có phòng, không tính tiến trình
            if (!UserSession.IsLoggedIn || string.IsNullOrEmpty(UserSession.UserId)) return;
            _reportedRunId = LevelEndController.RunId;
            LastPlayedLevelData.Set(level.ID); // cả khi đổi level trong ván (Next/Select Level) — lobby tự chọn theo level này

            // Server tự tính sao và mở khoá từ điểm + số người (bảng level của server).
            PendingGameResults.Enqueue(new GameResultRequestDto
            {
                UserId = UserSession.UserId,
                ResultId = Guid.NewGuid().ToString(),
                StageId = level.ID,
                Score = result.Total,
                PlayerCount = SessionPlayerCount.Current,
            });
            await PendingGameResults.FlushAsync();
        }
    }
}
