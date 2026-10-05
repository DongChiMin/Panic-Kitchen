using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Data
{
    [Serializable]
    public class ProfileResponseDto
    {
        public string FullName;       // Tên hiển thị (= user.FullName hoặc email prefix)
        public string Email;
        public string AvatarUrl;
        public string Description;
        public int MaxStage;          // Level / màn đã mở tối đa
        public int TotalPlayed;       // Tổng lượt chơi
        public int TotalStars;        // Tổng số sao
        public bool HasPassword;
        public bool IsGoogleAccount;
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
                request.SetRequestHeader("Authorization", $"Bearer {token}");
        }

        // ─── GET Profile ──────────────────────────────────────────────
        public static async Task<ProfileResponseDto> GetProfileAsync()
        {
            using var request = UnityWebRequest.Get(ApiConfig.ProfileUrl);
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success)
                return JsonUtility.FromJson<ProfileResponseDto>(request.downloadHandler.text);

            Debug.LogError($"[ProfileClient] GetProfile Error: {request.error} - {request.downloadHandler.text}");
            return null;
        }

        // ─── UPDATE Profile (multipart/form-data) ─────────────────────
        // avatarBytes: raw PNG/JPG bytes. Truyền null nếu không đổi avatar.
        // avatarFileName: ví dụ "avatar.png". Cần khi avatarBytes != null.
        public static async Task<string> UpdateProfileAsync(
            string fullName,
            string description,
            byte[] avatarBytes = null,
            string avatarFileName = "avatar.jpg")
        {
            var form = new WWWForm();

            if (!string.IsNullOrEmpty(fullName))
                form.AddField("fullName", fullName);

            // WWWForm hỗ trợ string rỗng, giúp user xoá description
            if (description != null)
                form.AddField("description", description);

            if (avatarBytes != null && avatarBytes.Length > 0)
                form.AddBinaryData("avatar", avatarBytes, avatarFileName, "image/jpeg");

            // UnityWebRequest.Post tạo request với WWWForm (multipart/form-data) tự động
            using var request = UnityWebRequest.Post(ApiConfig.ProfileUrl, form);
            request.method = "PUT"; // Ghi đè method thành PUT theo đúng API
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success)
            {
                // Trả về AvatarUrl mới (nếu có upload ảnh)
                var resp = JsonUtility.FromJson<UpdateProfileResponseDto>(request.downloadHandler.text);
                return resp?.AvatarUrl ?? string.Empty;
            }

            Debug.LogError($"[ProfileClient] UpdateProfile Error: {request.error} - {request.downloadHandler.text}");
            return null; // null = thất bại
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

            using var request = new UnityWebRequest($"{ApiConfig.ProfileUrl}/change-password", "POST");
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

        // ─── Internal DTO ─────────────────────────────────────────────
        [Serializable]
        private class UpdateProfileResponseDto
        {
            public string message;
            public string AvatarUrl;
        }
    }
}
