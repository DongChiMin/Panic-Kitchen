using DongChiMin.Shared;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    /// <summary>
    /// Xóa dữ liệu cá nhân của tài khoản đang đăng nhập trong PlayerPrefs để test lại luồng "lần đầu"
    /// (popup tutorial, bạn bè đã biết, level chơi gần nhất, nhân vật đã chọn…).
    /// KHÔNG đụng token đăng nhập (AccessToken/RefreshToken), cài đặt âm thanh/đồ họa, và hàng đợi kết quả chưa gửi
    /// (<c>PK_PendingResults_</c>) để không làm mất tiến trình chưa đồng bộ lên server.
    /// Tên key phải khớp class sở hữu từng key — thêm dữ liệu per-user mới thì thêm vào <see cref="KeyPrefixes"/>.
    /// </summary>
    public static class PersonalDataReset
    {
        /// <summary>Tiền tố key theo UserId (key đầy đủ = prefix + UserId).</summary>
        private static readonly string[] KeyPrefixes =
        {
            "TutorialPrompted_",       // TutorialPromptData
            "FR_KnownFriends_",        // FriendRequestData
            "FR_LastViewed_",          // FriendRequestData
            "PK_LastPlayedLevel_",     // LastPlayedLevelData
            "PK_SelectedCharacter_",   // CharacterSessionData
        };

        public static string CurrentUserLabel =>
            string.IsNullOrEmpty(UserSession.UserId) ? "(chưa đăng nhập)" : UserSession.UserId;

        /// <summary>Xóa các key của tài khoản hiện tại. Trả số key đã xóa; -1 nếu chưa đăng nhập.</summary>
        public static int ClearCurrentUser()
        {
            string userId = UserSession.UserId;
            if (string.IsNullOrEmpty(userId)) return -1;

            int removed = 0;
            foreach (string prefix in KeyPrefixes)
            {
                string key = prefix + userId;
                if (!PlayerPrefs.HasKey(key)) continue;
                PlayerPrefs.DeleteKey(key);
                removed++;
            }
            PlayerPrefs.Save();
            CharacterSessionData.LoadForUser(userId); // nạp lại bộ nhớ: nhân vật về mặc định
            return removed;
        }
    }
}
