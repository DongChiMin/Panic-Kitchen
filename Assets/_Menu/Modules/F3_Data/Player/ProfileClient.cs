using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Menu.Data
{
    [Serializable]
    public class ProfileResponseDto
    {
        public string FullName;
        public string AvatarUrl;
        public string Description;
        public int MaxStage;
        public int TotalPlayed;
        public int TotalStars;
        public string Relationship;
        public UserProgressDto[] Progresses;
    }

    [Serializable]
    public class UserProgressDto
    {
        public string StageId;
        public int Score;
        public string UpdateAt;
    }

    [Serializable]
    public class UpdateProfileRequestDto
    {
        public string FullName;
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
            string token = UserSession.AccessToken;
            if (!string.IsNullOrEmpty(token))
                request.SetRequestHeader("Authorization", $"Bearer {token}");
        }

        // ─── GET Profile ──────────────────────────────────────────────
        public static async Task<ProfileResponseDto> GetProfileAsync(string userId = null)
        {
            string url = string.IsNullOrEmpty(userId) ? ApiConfig.Profile.Base : $"{ApiConfig.Profile.Base}/{userId}";
            using var request = UnityWebRequest.Get(url);
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string json = request.downloadHandler.text;
                return JsonUtility.FromJson<ProfileResponseDto>(json);
            }

            if (request.responseCode == 401)
            {
                bool refreshed = await UserSession.TryRefreshAsync();
                if (refreshed) return await GetProfileAsync(userId);
            }

            Debug.LogError($"[ProfileClient] GetProfile Error: {request.error} - {request.downloadHandler.text}");
            return null;
        }

        // ─── PUT /api/profile — cập nhật FullName và Description (JSON) ──
        public static async Task<bool> UpdateProfileAsync(string fullName, string description)
        {
            var reqDto = new UpdateProfileRequestDto { FullName = fullName, Description = description };
            string json = JsonUtility.ToJson(reqDto);

            using var request = new UnityWebRequest(ApiConfig.Profile.Base, "PUT");
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success) return true;

            Debug.LogError($"[ProfileClient] UpdateProfile Error: {request.error} - {request.downloadHandler.text}");
            return false;
        }

        // ─── POST /api/profile/avatar — upload ảnh avatar (multipart) ──
        public static async Task<string> UpdateAvatarAsync(byte[] avatarBytes, string avatarFileName = "avatar.jpg")
        {
            if (avatarBytes == null || avatarBytes.Length == 0) return null;

            var form = new WWWForm();
            form.AddBinaryData("avatar", avatarBytes, avatarFileName, "image/jpeg");

            using var request = UnityWebRequest.Post(ApiConfig.Profile.Avatar, form);
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success)
            {
                var resp = JsonUtility.FromJson<AvatarResponseDto>(request.downloadHandler.text);
                return resp?.AvatarUrl ?? string.Empty;
            }

            Debug.LogError($"[ProfileClient] UpdateAvatar Error: {request.error} - {request.downloadHandler.text}");
            return null;
        }

        // ─── Tải ảnh từ URL (dùng để hiển thị avatar) ─────────────────
        public static async Task<Texture2D> DownloadAvatarAsync(string url)
        {
            if (string.IsNullOrEmpty(url)) return null;

            using var request = UnityWebRequestTexture.GetTexture(url);
            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success)
                return DownloadHandlerTexture.GetContent(request);

            Debug.LogWarning($"[ProfileClient] Avatar download failed: {request.error}");
            return null;
        }

        // ─── CHANGE Password ──────────────────────────────────────────
        public static async Task<bool> ChangePasswordAsync(string oldPassword, string newPassword)
        {
            var reqDto = new ChangePasswordRequestDto { OldPassword = oldPassword, NewPassword = newPassword };
            string json = JsonUtility.ToJson(reqDto);

            using var request = new UnityWebRequest(ApiConfig.Profile.ChangePassword, "POST");
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success) return true;

            Debug.LogError($"[ProfileClient] ChangePassword Error: {request.error} - {request.downloadHandler.text}");
            return false;
        }

        // ─── Internal DTOs ────────────────────────────────────────────
        [Serializable]
        private class AvatarResponseDto
        {
            public string message;
            public string AvatarUrl;
        }
    }
}
