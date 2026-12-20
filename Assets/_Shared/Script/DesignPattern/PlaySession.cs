using UnityEngine;

namespace DongChiMin.Shared
{
    /// <summary>
    /// Số thứ tự của phiên Play hiện tại. Project tắt Domain Reload khi vào Play Mode, nên các tác vụ async
    /// (Task/await) còn dang dở của phiên trước KHÔNG bị hủy khi bấm Stop: chúng vẫn chạy tiếp trong phiên sau
    /// và chạm vào object đã bị Destroy. Tác vụ dài nên lưu <see cref="Id"/> lúc bắt đầu và gọi
    /// <see cref="IsStale"/> sau mỗi await để tự dừng nếu phiên đã đổi.
    /// </summary>
    public static class PlaySession
    {
        public static int Id { get; private set; }

        public static bool IsStale(int sessionId) => sessionId != Id;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin() => Id++;
    }
}
