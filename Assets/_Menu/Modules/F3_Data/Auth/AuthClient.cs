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

        private static async Task<T> PostAsync<T>(string url, string json) where T : class
        {
            using var request = new UnityWebRequest(url, "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            var operation = request.SendWebRequest();
            while (!operation.isDone)
                await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success)
                return JsonUtility.FromJson<T>(request.downloadHandler.text);

            // Nếu có lỗi, bóc tách chuỗi JSON trả về để lấy "message"
            string errorMsg = request.error;
            try
            {
                var errorDto = JsonUtility.FromJson<ErrorResponseDto>(request.downloadHandler.text);
                if (errorDto != null && !string.IsNullOrEmpty(errorDto.message))
                    errorMsg = errorDto.message;
            }
            catch { }

            throw new Exception(errorMsg);
        }
    }
}
