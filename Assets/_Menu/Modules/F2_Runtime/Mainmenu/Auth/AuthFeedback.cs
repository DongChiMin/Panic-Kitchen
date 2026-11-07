using System;
using System.Text.RegularExpressions;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>Thông báo và kiểm tra đầu vào dùng chung cho panel Login/Register.</summary>
    public static class AuthFeedback
    {
        public const int MinPasswordLength = 6; // khớp ChangePasswordController

        private static readonly Regex EmailPattern = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        public static bool IsValidEmail(string email) => !string.IsNullOrEmpty(email) && EmailPattern.IsMatch(email);

        // Lỗi/thành công hiện bằng toast dùng chung (panel không còn dòng thông báo riêng).
        public static void ShowError(string message) => DongChiMin.Shared.ToastData.Error(message);
        public static void ShowSuccess(string message) => DongChiMin.Shared.ToastData.Success(message);

        /// <summary>Đổi lỗi kỹ thuật/server thành câu người chơi hiểu và biết cách xử lý.</summary>
        public static string Friendly(Exception ex)
        {
            if (ex is ApiRequestException api)
            {
                if (api.StatusCode == 0) return "Can't reach the server. Check your internet connection and try again.";
                if (api.StatusCode >= 500) return "The server is having problems. Please try again in a moment.";
            }

            string message = ex.Message ?? string.Empty;
            if (message.Contains("Invalid credentials")) return "Incorrect email or password.";
            if (message.Contains("Email already exists")) return "This email is already registered. Try logging in instead.";
            if (message.Contains("deactivated")) return "This account has been disabled. Please contact support.";
            if (message.Contains("Email and password are required")) return "Please enter your email and password.";
            return string.IsNullOrWhiteSpace(message) ? "Something went wrong. Please try again." : message;
        }
    }
}
