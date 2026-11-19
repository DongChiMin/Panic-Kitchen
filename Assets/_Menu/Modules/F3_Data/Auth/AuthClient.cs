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

        [Serializable] private class ForgotPasswordRequestDto { public string Email; }
        [Serializable] private class ResetPasswordRequestDto { public string Email; public string Code; public string NewPassword; }
        [Serializable] public class MessageResponseDto { public string message; }

        /// <summary>Gửi mã đặt lại mật khẩu (6 số) tới email. Lỗi → ném ApiRequestException kèm message của server.</summary>
        public static async Task<string> ForgotPasswordAsync(string email)
        {
            var dto = new ForgotPasswordRequestDto { Email = email };
            var response = await PostAsync<MessageResponseDto>(ApiConfig.Auth.ForgotPassword, JsonUtility.ToJson(dto));
            return response?.message;
        }

        /// <summary>Đặt mật khẩu mới bằng mã vừa nhận. Lỗi → ném ApiRequestException.</summary>
        public static async Task<string> ResetPasswordAsync(string email, string code, string newPassword)
        {
            var dto = new ResetPasswordRequestDto { Email = email, Code = code, NewPassword = newPassword };
            var response = await PostAsync<MessageResponseDto>(ApiConfig.Auth.ResetPassword, JsonUtility.ToJson(dto));
            return response?.message;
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
