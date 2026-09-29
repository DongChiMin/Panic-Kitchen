using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Data
{
    [Serializable]
    public class ProfileResponseDto
    {
        public string Username;
        public string DisplayName;
        public string Email;
        public string AvatarUrl;
        public string Description;
        public int Level;
        public int TotalGames;
        public int Stars;
    }

    [Serializable]
    public class UpdateProfileRequestDto
    {
        public string DisplayName;
        public string AvatarUrl;
        public string Description;
    }

    [Serializable]
    public class ChangePasswordRequestDto
    {
        public string OldPassword;
        public string NewPassword;
    }

    public static class ProfileClient
    {
        private static void SetAuthHeader(UnityWebRequest request)
        {
            string token = PlayerPrefs.GetString("AccessToken", "");
            if (!string.IsNullOrEmpty(token))
            {
                request.SetRequestHeader("Authorization", $"Bearer {token}");
            }
        }

        public static async Task<ProfileResponseDto> GetProfileAsync()
        {
            using (var request = UnityWebRequest.Get(ApiConfig.ProfileUrl))
            {
                SetAuthHeader(request);
                
                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Yield();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    return JsonUtility.FromJson<ProfileResponseDto>(request.downloadHandler.text);
                }
                
                Debug.LogError($"[ProfileClient] GetProfile Error: {request.error} - {request.downloadHandler.text}");
                return null;
            }
        }

        public static async Task<bool> UpdateProfileAsync(string displayName, string avatarUrl, string description)
        {
            var reqDto = new UpdateProfileRequestDto { DisplayName = displayName, AvatarUrl = avatarUrl, Description = description };
            string json = JsonUtility.ToJson(reqDto);
            
            using (var request = new UnityWebRequest(ApiConfig.ProfileUrl, "PUT"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                SetAuthHeader(request);

                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Yield();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    return true;
                }
                
                Debug.LogError($"[ProfileClient] UpdateProfile Error: {request.error} - {request.downloadHandler.text}");
                return false;
            }
        }

        public static async Task<bool> ChangePasswordAsync(string oldPassword, string newPassword)
        {
            var reqDto = new ChangePasswordRequestDto { OldPassword = oldPassword, NewPassword = newPassword };
            string json = JsonUtility.ToJson(reqDto);
            
            using (var request = new UnityWebRequest($"{ApiConfig.ProfileUrl}/change-password", "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                SetAuthHeader(request);

                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Yield();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    return true;
                }
                
                Debug.LogError($"[ProfileClient] ChangePassword Error: {request.error} - {request.downloadHandler.text}");
                return false;
            }
        }
    }
}
