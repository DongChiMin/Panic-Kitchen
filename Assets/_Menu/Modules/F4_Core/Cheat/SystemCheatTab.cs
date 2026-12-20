#if UNITY_EDITOR || DEVELOPMENT_BUILD
using DongChiMin.Shared;
using DongChiMin.Shared.Cheats;
using PanicKitchen.Menu.Data;
using UnityEngine;

namespace PanicKitchen.Menu.Core
{
    /// <summary>Tab "System" của Cheat Panel (khu _Menu): mở khóa level, xóa dữ liệu cá nhân. Thêm nút mới = thêm một dòng.</summary>
    internal static class SystemCheatTab
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            var tab = CheatRegistry.GetOrCreateTab("System", 20);
            tab.AddLabel(() => $"User: {PersonalDataReset.CurrentUserLabel}");

            tab.AddToggle("Mở khóa mọi level (mở lại bảng Level để cập nhật)",
                () => DebugUnlockState.UnlockAll, on => DebugUnlockState.UnlockAll = on);

            tab.AddButton("Xóa dữ liệu cá nhân (tutorial, bạn bè, level cuối...)", ConfirmClear,
                () => !string.IsNullOrEmpty(UserSession.UserId));
        }

        private static void ConfirmClear()
        {
            ConfirmData.Ask("Xóa dữ liệu cá nhân",
                "Xóa cờ tutorial, danh sách bạn đã biết, level chơi gần nhất và nhân vật đã chọn của tài khoản này?\n" +
                "Token đăng nhập, cài đặt và kết quả chưa gửi lên server được giữ nguyên.",
                () =>
                {
                    int removed = PersonalDataReset.ClearCurrentUser();
                    Debug.Log($"[Cheat] Đã xóa {removed} key PlayerPrefs của tài khoản.");
                },
                "Xóa");
        }
    }
}
#endif
