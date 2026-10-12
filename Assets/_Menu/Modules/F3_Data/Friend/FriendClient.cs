using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Menu.Data
{
    public enum FriendRelationship
    {
        Stranger,
        Friend
    }

    public enum OnlineStatus
    {
        Offline,
        Online,
        InLobby,
        InGame
    }

    [Serializable]
    public class PlayerSearchResultDto
    {
        public string UserId;
        public string FullName;
        public string AvatarUrl;
        public string Relationship; // "Stranger" | "Friend"
        public string Status;       // "Offline" | "Online" | "InLobby" | "InGame"
        public string CurrentRoomId;
    }

    [Serializable]
    public class PlayerSearchResultListDto
    {
        public List<PlayerSearchResultDto> Players;
    }

    [Serializable]
    public class FriendActionResponseDto
    {
        public string Message;
    }

    [Serializable]
    public class SendFriendRequestDto
    {
        public string TargetUserId;
    }

    [Serializable]
    public class FriendRequestDto
    {
        public string RequestId;
        public string UserId;
        public string FullName;
        public string AvatarUrl;
        public string Status;
        public string RequestStatus;
        public string CreateAt;

        // Support camelCase from SignalR / JSON
        [SerializeField] private string requestId;
        [SerializeField] private string userId;
        [SerializeField] private string fullName;
        [SerializeField] private string avatarUrl;
        [SerializeField] private string status;
        [SerializeField] private string requestStatus;
        [SerializeField] private string createAt;

        public void Normalize()
        {
            if (string.IsNullOrEmpty(RequestId) && !string.IsNullOrEmpty(requestId)) RequestId = requestId;
            if (string.IsNullOrEmpty(UserId) && !string.IsNullOrEmpty(userId)) UserId = userId;
            if (string.IsNullOrEmpty(FullName) && !string.IsNullOrEmpty(fullName)) FullName = fullName;
            if (string.IsNullOrEmpty(AvatarUrl) && !string.IsNullOrEmpty(avatarUrl)) AvatarUrl = avatarUrl;
            if (string.IsNullOrEmpty(Status) && !string.IsNullOrEmpty(status)) Status = status;
            if (string.IsNullOrEmpty(RequestStatus) && !string.IsNullOrEmpty(requestStatus)) RequestStatus = requestStatus;
            if (string.IsNullOrEmpty(CreateAt) && !string.IsNullOrEmpty(createAt)) CreateAt = createAt;
        }
    }

    [Serializable]
    public class FriendRequestListDto
    {
        public List<FriendRequestDto> Requests;
    }

    // ─── FriendClient ─────────────────────────────────────────────────────────
    public static class FriendClient
    {
        private static string FriendUrl => $"{ApiConfig.BaseServerUrl}/api/friend";

        private static void SetAuthHeader(UnityWebRequest request)
        {
            string token = UserSession.AccessToken;
            if (!string.IsNullOrEmpty(token))
                request.SetRequestHeader("Authorization", $"Bearer {token}");
        }

        public static async Task<List<PlayerSearchResultDto>> GetFriendsAsync()
        {
            using var request = UnityWebRequest.Get($"{FriendUrl}");
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string json = $"{{\"Players\":{request.downloadHandler.text}}}";
                var result = JsonUtility.FromJson<PlayerSearchResultListDto>(json);
                return result?.Players ?? new List<PlayerSearchResultDto>();
            }

            if (request.responseCode == 401)
            {
                bool refreshed = await UserSession.TryRefreshAsync();
                if (refreshed) return await GetFriendsAsync();
            }

            Debug.LogError($"[FriendClient] GetFriends Error: {request.error} - {request.downloadHandler.text}");
            return new List<PlayerSearchResultDto>();
        }

        public static async Task<List<PlayerSearchResultDto>> SearchPlayersAsync(string query)
        {
            string encodedQuery = UnityWebRequest.EscapeURL(query ?? "");
            using var request = UnityWebRequest.Get($"{FriendUrl}/search?name={encodedQuery}");
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success)
            {
                // Wrap để JsonUtility đọc được root-level array
                string json = $"{{\"Players\":{request.downloadHandler.text}}}";
                var result = JsonUtility.FromJson<PlayerSearchResultListDto>(json);
                return result?.Players ?? new List<PlayerSearchResultDto>();
            }

            Debug.LogError($"[FriendClient] SearchPlayers Error: {request.error} - {request.downloadHandler.text}");
            return new List<PlayerSearchResultDto>();
        }

        public static async Task<bool> SendFriendRequestAsync(string targetUserId)
        {
            string json = JsonUtility.ToJson(new SendFriendRequestDto { TargetUserId = targetUserId });
            using var request = new UnityWebRequest($"{FriendUrl}/request", "POST");
            byte[] body = Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success) return true;

            Debug.LogError($"[FriendClient] SendFriendRequest Error: {request.error} - {request.downloadHandler.text}");
            return false;
        }

        public static async Task<bool> RemoveFriendAsync(string targetUserId)
        {
            using var request = new UnityWebRequest($"{FriendUrl}/{targetUserId}", "DELETE");
            request.downloadHandler = new DownloadHandlerBuffer();
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success) return true;

            Debug.LogError($"[FriendClient] RemoveFriend Error: {request.error} - {request.downloadHandler.text}");
            return false;
        }

        public static async Task<List<FriendRequestDto>> GetFriendRequestsAsync()
        {
            using var request = UnityWebRequest.Get($"{FriendUrl}/request");
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string json = $"{{\"Requests\":{request.downloadHandler.text}}}";
                var result = JsonUtility.FromJson<FriendRequestListDto>(json);
                return result?.Requests ?? new List<FriendRequestDto>();
            }

            Debug.LogError($"[FriendClient] GetFriendRequests Error: {request.error} - {request.downloadHandler.text}");
            return new List<FriendRequestDto>();
        }

        public static async Task<bool> AcceptFriendRequestAsync(string requestId)
        {
            using var request = new UnityWebRequest($"{FriendUrl}/request/{requestId}/accept", "POST");
            request.downloadHandler = new DownloadHandlerBuffer();
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success) return true;

            Debug.LogError($"[FriendClient] AcceptFriendRequest Error: {request.error} - {request.downloadHandler.text}");
            return false;
        }

        public static async Task<bool> RejectFriendRequestAsync(string requestId)
        {
            using var request = new UnityWebRequest($"{FriendUrl}/request/{requestId}/reject", "POST");
            request.downloadHandler = new DownloadHandlerBuffer();
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success) return true;

            Debug.LogError($"[FriendClient] RejectFriendRequest Error: {request.error} - {request.downloadHandler.text}");
            return false;
        }
    }
}
