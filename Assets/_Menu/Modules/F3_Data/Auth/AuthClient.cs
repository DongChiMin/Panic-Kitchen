using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Menu.Data
{
    [Serializable]
    public class RegisterRequestDto
    {
        public string Email;
        public string Password;
        public string Username;
    }

    [Serializable]
    public class LoginRequestDto
    {
        public string Email;
        public string Password;
    }

    [Serializable]
    public class GoogleLoginRequestDto
    {
        public string IdToken;
    }

    [Serializable]
    public class RestoreAccountRequestDto
    {
        public string Email;
        public string Password;
    }

    [Serializable]
    public class RestoreGoogleAccountRequestDto
    {
        public string GoogleIdToken;
    }

    [Serializable]
    public class RefreshTokenRequestDto
    {
        public string RefreshToken;
    }

    [Serializable]
    public class AuthResponseDto
    {
        public string AccessToken;
        public string RefreshToken;
        public string UserId;
        public string Username;
        public string Email;
        public string AvatarUrl;
        /// <summary>Server bật cờ này duy nhất ở phản hồi của lần tạo tài khoản.</summary>
        public bool IsNewAccount;
    }

    [Serializable]
    public class ErrorResponseDto
    {
        public string message;
        public string Message => message;
    }

    public static class AuthClient
    {
        public static async Task<AuthResponseDto> LoginAsync(string email, string password)
        {
            var reqDto = new LoginRequestDto { Email = email, Password = password };
            return await PostAsync<AuthResponseDto>(ApiConfig.Auth.Login, JsonUtility.ToJson(reqDto));
        }

        public static async Task<AuthResponseDto> RegisterAsync(string email, string password, string username)
        {
            var reqDto = new RegisterRequestDto { Email = email, Password = password, Username = username };
            return await PostAsync<AuthResponseDto>(ApiConfig.Auth.Register, JsonUtility.ToJson(reqDto));
        }

        public static async Task<AuthResponseDto> GoogleLoginAsync(string firebaseIdToken)
        {
            var reqDto = new GoogleLoginRequestDto { IdToken = firebaseIdToken };
            return await PostAsync<AuthResponseDto>(ApiConfig.Auth.Google, JsonUtility.ToJson(reqDto));
        }

        public static async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken)
        {
            var reqDto = new RefreshTokenRequestDto { RefreshToken = refreshToken };
            return await PostAsync<AuthResponseDto>(ApiConfig.Auth.Refresh, JsonUtility.ToJson(reqDto));
        }

        // ===== Lấy lại mật khẩu (API /api/auth/password-recovery của nhánh server_be) =====
        [Serializable] private class RecoveryEmailRequestDto { public string Email; }
        [Serializable] private class VerifyRecoveryOtpRequestDto { public string Email; public string Otp; }
        [Serializable] private class ResetRecoveryPasswordRequestDto { public string Email; public string ResetToken; public string NewPassword; public string ConfirmPassword; }

        [Serializable]
        public class RecoveryResponseDto
        {
            public string message;
            public string resetToken;
            public int expiresInSeconds;
            public int retryAfterSeconds;
        }

        /// <summary>Bước 1: gửi OTP 8 ký tự (chữ + số) tới email. Lỗi (429 chờ gửi lại, 503 chưa cấu hình SMTP...) → ApiRequestException.</summary>
        public static Task<RecoveryResponseDto> RequestPasswordRecoveryOtpAsync(string email) =>
            PostAsync<RecoveryResponseDto>(ApiConfig.Auth.PasswordRecoveryRequestOtp,
                JsonUtility.ToJson(new RecoveryEmailRequestDto { Email = email }));

        /// <summary>Bước 2: xác thực OTP → nhận resetToken (hạn 5 phút).</summary>
        public static Task<RecoveryResponseDto> VerifyPasswordRecoveryOtpAsync(string email, string otp) =>
            PostAsync<RecoveryResponseDto>(ApiConfig.Auth.PasswordRecoveryVerifyOtp,
                JsonUtility.ToJson(new VerifyRecoveryOtpRequestDto { Email = email, Otp = otp }));

        /// <summary>Bước 3: đặt mật khẩu mới bằng resetToken (8–72 ký tự, phải nhập lại khớp).</summary>
        public static Task<RecoveryResponseDto> ResetRecoveredPasswordAsync(string email, string resetToken, string newPassword, string confirmPassword) =>
            PostAsync<RecoveryResponseDto>(ApiConfig.Auth.PasswordRecoveryReset,
                JsonUtility.ToJson(new ResetRecoveryPasswordRequestDto
                {
                    Email = email, ResetToken = resetToken, NewPassword = newPassword, ConfirmPassword = confirmPassword
                }));

        public static async Task RestoreAccountAsync(string email, string password, string googleIdToken = null)
        {
            var json = string.IsNullOrEmpty(googleIdToken)
                ? JsonUtility.ToJson(new RestoreAccountRequestDto { Email = email, Password = password })
                : JsonUtility.ToJson(new RestoreGoogleAccountRequestDto { GoogleIdToken = googleIdToken });
            await PostAsync<ErrorResponseDto>(ApiConfig.Account.Restore, json);
        }

        private static async Task<T> PostAsync<T>(string url, string json) where T : class
        {
            return await ApiHttpClient.SendJsonAsync<T>(() =>
            {
                var request = new UnityWebRequest(url, "POST");
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                return request;
            }, authenticated: false, refreshOnUnauthorized: false);
        }
    }
}
