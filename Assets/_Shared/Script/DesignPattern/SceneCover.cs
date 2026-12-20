using System;
using System.Threading.Tasks;

namespace DongChiMin.Shared
{
    /// <summary>
    /// Cầu nối để code mạng (không thấy assembly UI) che đen màn hình và chờ che kín TRƯỚC khi đổi scene
    /// (Retry / Next Level / Return to Lobby), tránh lộ scene mới trong lúc màn đen còn đang mờ vào.
    /// GameplayLoadingScreen đăng ký các delegate này khi khởi tạo; chưa đăng ký thì mọi hàm là no-op.
    /// </summary>
    public static class SceneCover
    {
        /// <summary>(toGameplay, message) → Task hoàn thành khi màn đen đã che kín.</summary>
        public static Func<bool, string, Task> Begin;
        public static Action Cancel;

        public static Task CoverForGameplayAsync() => Begin != null ? Begin(true, null) : Task.CompletedTask;
        public static Task CoverForMenuAsync(string message) => Begin != null ? Begin(false, message) : Task.CompletedTask;
        public static void CancelCover() => Cancel?.Invoke();
    }
}
