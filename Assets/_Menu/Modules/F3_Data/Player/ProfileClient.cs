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
        public string Status;
        public UserProgressDto[] Progresses;
    }

    [Serializable]
    public class UserProgressDto
    {
        public string StageId;
        public int Score;
        public int StarCollected;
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
        // ─── GET Profile ──────────────────────────────────────────────
        public static async Task<ProfileResponseDto> GetProfileAsync(string userId = null)
        {
            string url = string.IsNullOrEmpty(userId) ? ApiConfig.Profile.Base : $"{ApiConfig.Profile.Base}/{userId}";
            // Gửi nốt kết quả còn chờ trước khi đọc hồ sơ của mình, để sao và MaxStage đã tính cả chúng.
            if (string.IsNullOrEmpty(userId)) await PendingGameResults.FlushAsync();
            try
            {
                var profile = await ApiHttpClient.SendJsonAsync<ProfileResponseDto>(() => UnityWebRequest.Get(url));
                // Hồ sơ của chính mình → cập nhật sao theo level cho lobby / danh sách level.
                if (profile != null && string.IsNullOrEmpty(userId)) LevelProgressData.SetFromProfile(profile.Progresses);
                return profile;
            }
            catch (Exception ex) { Debug.LogError($"[ProfileClient] GetProfile failed: {ex.Message}"); }
            return null;
        }

        // ─── PUT /api/profile — cập nhật FullName và Description (JSON) ──
        public static async Task<bool> UpdateProfileAsync(string fullName, string description)
        {
            var reqDto = new UpdateProfileRequestDto { FullName = fullName, Description = description };
            string json = JsonUtility.ToJson(reqDto);

            try
            {
                await ApiHttpClient.SendAsync(() => JsonRequest(ApiConfig.Profile.Base, "PUT", json));
                return true;
            }
            catch (Exception ex) { Debug.LogError($"[ProfileClient] UpdateProfile failed: {ex.Message}"); return false; }
        }

        // ─── POST /api/profile/avatar — upload ảnh avatar (multipart) ──
        // Trả (url, error): error là lý do server từ chối (vd "Avatar file size must be under 5MB") để hiện lên toast.
        public static async Task<(string url, string error)> UpdateAvatarAsync(byte[] avatarBytes, string avatarFileName = "avatar.jpg")
        {
            if (avatarBytes == null || avatarBytes.Length == 0) return (null, "No image selected.");

            try
            {
                var json = await ApiHttpClient.SendAsync(() =>
                {
                    var form = new WWWForm();
                    form.AddBinaryData("avatar", avatarBytes, avatarFileName, "image/jpeg");
                    return UnityWebRequest.Post(ApiConfig.Profile.Avatar, form);
                });
                var resp = JsonUtility.FromJson<AvatarResponseDto>(json);
                return (resp?.AvatarUrl ?? string.Empty, null);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ProfileClient] UpdateAvatar failed: {ex.Message}");
                return (null, ex.Message);
            }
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

            try
            {
                await ApiHttpClient.SendAsync(() => JsonRequest(ApiConfig.Profile.ChangePassword, "POST", json));
                return true;
            }
            catch (Exception ex) { Debug.LogError($"[ProfileClient] ChangePassword failed: {ex.Message}"); return false; }
        }

        private static UnityWebRequest JsonRequest(string url, string method, string json)
        {
            var request = new UnityWebRequest(url, method)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer()
            };
            request.SetRequestHeader("Content-Type", "application/json");
            return request;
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
