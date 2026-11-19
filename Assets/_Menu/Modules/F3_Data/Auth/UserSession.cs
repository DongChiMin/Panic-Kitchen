using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    public static class UserSession
    {
        public static string AccessToken  { get; private set; }
        public static string RefreshToken { get; private set; }
        public static string UserId       { get; private set; }
        public static string Username     { get; private set; }
        public static string Email        { get; private set; }
        public static string AvatarUrl    { get; private set; }

        public static bool IsLoggedIn => !string.IsNullOrEmpty(AccessToken);

        private static Task<bool> _refreshTask;
        private static int _sessionGeneration;
        public static event Action OnSessionRevoked;

        private static string GetKey(string key)
        {
#if UNITY_EDITOR
            try
            {
                string projectPath = Path.GetDirectoryName(Application.dataPath);
                if (!string.IsNullOrEmpty(projectPath))
                {
                    string cloneFile = Path.Combine(projectPath, ".clone");
                    if (File.Exists(cloneFile))
                    {
                        string folderName = Path.GetFileName(projectPath);
                        int cloneIndex = folderName.LastIndexOf("_clone", StringComparison.OrdinalIgnoreCase);
                        if (cloneIndex >= 0)
                            return folderName.Substring(cloneIndex) + "_" + key;
                        return "clone_" + key;
                    }
                }
            }
            catch { }
#endif
            return key;
        }

        public static void CreateSession(string accessToken, string refreshToken, string userId, string username, string email, string avatarUrl)
        {
            _sessionGeneration++;
            _refreshTask = null;
            AccessToken  = accessToken;
            RefreshToken = refreshToken;
            UserId       = userId;
            Username     = username;
            Email        = email;
            AvatarUrl    = avatarUrl;

            PlayerPrefs.SetString(GetKey("AccessToken"),  Encrypt(accessToken));
            PlayerPrefs.SetString(GetKey("RefreshToken"), Encrypt(refreshToken));
            PlayerPrefs.Save();

            DongChiMin.Shared.CharacterSessionData.LoadForUser(userId); // nhân vật đã chọn lần trước của tài khoản này

            MenuRealtimeData.Instance?.Connect();
        }

        public static void LoadSessionFromDisk()
        {
            string encryptedAccess  = PlayerPrefs.GetString(GetKey("AccessToken"),  string.Empty);
            string encryptedRefresh = PlayerPrefs.GetString(GetKey("RefreshToken"), string.Empty);

            if (!string.IsNullOrEmpty(encryptedAccess) && !string.IsNullOrEmpty(encryptedRefresh))
            {
                _sessionGeneration++;
                AccessToken  = Decrypt(encryptedAccess);
                RefreshToken = Decrypt(encryptedRefresh);
            }
        }

        public static async Task<bool> TryRefreshAsync()
        {
            if (_refreshTask != null)
                return await _refreshTask;

            if (string.IsNullOrEmpty(RefreshToken))
                return false;

            var task = DoRefreshAsync(RefreshToken, _sessionGeneration);
            _refreshTask = task;
            try { return await task; }
            finally
            {
                if (ReferenceEquals(_refreshTask, task)) _refreshTask = null;
            }
        }

        private static async Task<bool> DoRefreshAsync(string refreshToken, int sessionGeneration)
        {
            try
            {
                var response = await AuthClient.RefreshTokenAsync(refreshToken);
                if (response != null && !string.IsNullOrEmpty(response.AccessToken) &&
                    sessionGeneration == _sessionGeneration && RefreshToken == refreshToken)
                {
                    CreateSession(
                        response.AccessToken,
                        response.RefreshToken,
                        response.UserId,
                        response.Username,
                        response.Email,
                        response.AvatarUrl
                    );
                    return true;
                }
            }
            catch (ApiRequestException ex) when (ex.StatusCode == 401)
            {
                OnSessionRevoked?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[UserSession] Token refresh failed: {ex.Message}");
            }
            return false;
        }

        public static void ClearSession()
        {
            _sessionGeneration++;
            AccessToken  = null;
            RefreshToken = null;
            UserId       = null;
            Username     = null;
            Email        = null;
            AvatarUrl    = null;
            _refreshTask = null;

            PlayerPrefs.DeleteKey(GetKey("AccessToken"));
            PlayerPrefs.DeleteKey(GetKey("RefreshToken"));
            PlayerPrefs.Save();

            LevelProgressData.Clear(); // sao của tài khoản cũ không được lộ sang tài khoản khác
            DongChiMin.Shared.CharacterSessionData.LoadForUser(null);
            MenuRealtimeData.Instance?.ClearOnLogout();
        }

        // Backend trả Username = FullName nên đổi tên ở Edit Profile phải đồng bộ lại ở đây (menu, lobby đọc từ session).
        /// <summary>Tên/avatar trong session vừa đổi (Edit Profile) → menu vẽ lại, lobby gửi lại thông tin cho host.</summary>
        public static event Action ProfileChanged;

        public static void UpdateUsername(string username)
        {
            if (string.IsNullOrEmpty(username) || username == Username) return;
            Username = username;
            ProfileChanged?.Invoke();
        }

        public static void UpdateAvatarUrl(string avatarUrl)
        {
            if (avatarUrl == AvatarUrl) return;
            AvatarUrl = avatarUrl;
            ProfileChanged?.Invoke();
        }

        private const string SecretKey = "PanicKitchen_SuperSecret_2026";

        private static string Encrypt(string clearText)
        {
            if (string.IsNullOrEmpty(clearText)) return clearText;
            byte[] clearBytes = Encoding.UTF8.GetBytes(clearText);
            for (int i = 0; i < clearBytes.Length; i++)
                clearBytes[i] = (byte)(clearBytes[i] ^ SecretKey[i % SecretKey.Length]);
            return Convert.ToBase64String(clearBytes);
        }

        private static string Decrypt(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText)) return cipherText;
            try
            {
                byte[] cipherBytes = Convert.FromBase64String(cipherText);
                for (int i = 0; i < cipherBytes.Length; i++)
                    cipherBytes[i] = (byte)(cipherBytes[i] ^ SecretKey[i % SecretKey.Length]);
                return Encoding.UTF8.GetString(cipherBytes);
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
