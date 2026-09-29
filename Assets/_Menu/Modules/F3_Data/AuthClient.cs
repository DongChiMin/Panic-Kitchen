using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Data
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
    public class AuthResponseDto
    {
        public string AccessToken;
        public string RefreshToken;
        public string UserId;
        public string Username;
    }

    public static class AuthClient
    {

        public static async Task<AuthResponseDto> LoginAsync(string email, string password)
        {
            var reqDto = new LoginRequestDto { Email = email, Password = password };
            string json = JsonUtility.ToJson(reqDto);
            
            using (var request = new UnityWebRequest($"{ApiConfig.AuthUrl}/login", "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");

                var operation = request.SendWebRequest();
                while (!operation.isDone)
                    await Task.Yield();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    return JsonUtility.FromJson<AuthResponseDto>(request.downloadHandler.text);
                }
                else
                {
                    Debug.LogError($"[AuthClient] Login Error: {request.error} - {request.downloadHandler.text}");
                    return null;
                }
            }
        }

        public static async Task<AuthResponseDto> RegisterAsync(string email, string password, string username)
        {
            var reqDto = new RegisterRequestDto { Email = email, Password = password, Username = username };
            string json = JsonUtility.ToJson(reqDto);
            
            using (var request = new UnityWebRequest($"{ApiConfig.AuthUrl}/register", "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");

                var operation = request.SendWebRequest();
                while (!operation.isDone)
                    await Task.Yield();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    return JsonUtility.FromJson<AuthResponseDto>(request.downloadHandler.text);
                }
                else
                {
                    Debug.LogError($"[AuthClient] Register Error: {request.error} - {request.downloadHandler.text}");
                    return null;
                }
            }
        }
        
        // Cần truyền IdToken từ Google SDK bên trong Unity (ví dụ: Google Play Games Services hoặc Firebase Auth)
        public static async Task<AuthResponseDto> GoogleLoginAsync(string idToken)
        {
            string json = "{\"IdToken\":\"" + idToken + "\"}";
            
            using (var request = new UnityWebRequest($"{ApiConfig.AuthUrl}/google", "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");

                var operation = request.SendWebRequest();
                while (!operation.isDone)
                    await Task.Yield();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    return JsonUtility.FromJson<AuthResponseDto>(request.downloadHandler.text);
                }
                else
                {
                    Debug.LogError($"[AuthClient] Google Login Error: {request.error} - {request.downloadHandler.text}");
                    return null;
                }
            }
        }
    }
}
