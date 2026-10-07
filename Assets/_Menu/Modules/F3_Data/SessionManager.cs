using UnityEngine;

namespace PanicKitchen.Data
{
    /// <summary>
    /// Lưu ProfileResponseDto của người chơi hiện tại trong session.
    /// Dữ liệu được load từ server thông qua ProfileClient.GetProfileAsync().
    /// Không còn dùng mock data hay file JSON local.
    /// </summary>
    public static class SessionManager
    {
        private static ProfileResponseDto _current;

        public static ProfileResponseDto Current
        {
            get => _current;
        }

        public static void Apply(ProfileResponseDto profile)
        {
            _current = profile;
        }

        public static void Clear()
        {
            _current = null;
        }
    }
}
