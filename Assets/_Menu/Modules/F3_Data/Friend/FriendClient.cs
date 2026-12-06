using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Menu.Data
{
    public enum FriendRelationship { Stranger, Friend, RequestSent }

    public static class FriendRelationshipNames
    {
        public const string Friend = "Friend";
        public const string Stranger = "Stranger";
        public const string RequestSent = "RequestSent";
    }
    public enum OnlineStatus { Offline, Online, InLobby, InGame }

    [Serializable]
    public class PlayerSearchResultDto
    {
        public string UserId;
        public string FullName;
        public string AvatarUrl;
        public string Relationship;
        public string Status;
        public string CurrentRoomId;
        public OnlineStatus ParsedStatus => Enum.TryParse(Status, true, out OnlineStatus value) ? value : OnlineStatus.Offline;
    }

    [Serializable] public class PlayerSearchResultListDto { public List<PlayerSearchResultDto> Players; }
    [Serializable] public class FriendActionResponseDto { public string Message; public bool Accepted; }

    public enum FriendSendResult { Failed, Sent, BecameFriends }
    [Serializable] public class SendFriendRequestDto { public string TargetUserId; }

    /// <summary>Payload realtime cho Rejected/Cancelled/Removed: UserId = người kia, RequestId (nếu có).</summary>
    [Serializable] public class FriendEventDto { public string UserId; public string RequestId; }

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
        public void Normalize() { }
    }

    [Serializable] public class FriendRequestListDto { public List<FriendRequestDto> Requests; }

    public static class FriendClient
    {
        private static string FriendUrl => $"{ApiConfig.BaseApiUrl}/friend";

        public static async Task<List<PlayerSearchResultDto>> GetFriendsAsync(string query = "") =>
            await GetListAsync(SearchUrl(FriendUrl, query), raw =>
                JsonUtility.FromJson<PlayerSearchResultListDto>($"{{\"Players\":{raw}}}")?.Players ?? new List<PlayerSearchResultDto>());

        /// <param name="excludeFriends">true ở tab Add Friend: bỏ những người đã là bạn khỏi kết quả.</param>
        public static async Task<List<PlayerSearchResultDto>> SearchPlayersAsync(string query, bool excludeFriends = false) =>
            await GetListAsync(SearchUrl($"{FriendUrl}/search", query, excludeFriends), raw =>
                JsonUtility.FromJson<PlayerSearchResultListDto>($"{{\"Players\":{raw}}}")?.Players ?? new List<PlayerSearchResultDto>());

        public static async Task<FriendSendResult> SendFriendRequestAsync(string targetUserId)
        {
            try
            {
                var raw = await ApiHttpClient.SendAsync(() =>
                    JsonRequest($"{FriendUrl}/request", "POST", JsonUtility.ToJson(new SendFriendRequestDto { TargetUserId = targetUserId })));
                var response = string.IsNullOrEmpty(raw) ? null : JsonUtility.FromJson<FriendActionResponseDto>(raw);
                return response != null && response.Accepted ? FriendSendResult.BecameFriends : FriendSendResult.Sent;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FriendClient] SendFriendRequest failed: {ex.Message}");
                return FriendSendResult.Failed;
            }
        }

        public static async Task<bool> CancelFriendRequestAsync(string targetUserId) =>
            await SendActionAsync(() => UnityWebRequest.Delete($"{FriendUrl}/request/{targetUserId}"), "CancelFriendRequest");

        public static async Task<bool> RemoveFriendAsync(string targetUserId) =>
            await SendActionAsync(() => UnityWebRequest.Delete($"{FriendUrl}/{targetUserId}"), "RemoveFriend");

        public static async Task<List<FriendRequestDto>> GetFriendRequestsAsync(string query = "") =>
            await GetListAsync(SearchUrl($"{FriendUrl}/request", query), raw =>
                JsonUtility.FromJson<FriendRequestListDto>($"{{\"Requests\":{raw}}}")?.Requests ?? new List<FriendRequestDto>(),
                nullOnError: true); // lỗi mạng => null, để RefreshAsync giữ danh sách cũ thay vì xóa trống

        private static string SearchUrl(string url, string query, bool excludeFriends = false)
        {
            string result = string.IsNullOrWhiteSpace(query) ? url : $"{url}?name={UnityWebRequest.EscapeURL(query.Trim())}";
            if (!excludeFriends) return result;
            return result + (result.Contains("?") ? "&" : "?") + "excludeFriends=true";
        }

        public static async Task<bool> AcceptFriendRequestAsync(string requestId) =>
            await SendActionAsync(() => JsonRequest($"{FriendUrl}/request/{requestId}/accept", "POST"), "AcceptFriendRequest");

        public static async Task<bool> RejectFriendRequestAsync(string requestId) =>
            await SendActionAsync(() => JsonRequest($"{FriendUrl}/request/{requestId}/reject", "POST"), "RejectFriendRequest");

        private static async Task<List<T>> GetListAsync<T>(string url, Func<string, List<T>> parse, bool nullOnError = false)
        {
            try
            {
                var raw = await ApiHttpClient.SendAsync(() => UnityWebRequest.Get(url));
                return parse(raw) ?? new List<T>();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FriendClient] Request failed: {ex.Message}");
                return nullOnError ? null : new List<T>();
            }
        }

        private static UnityWebRequest JsonRequest(string url, string method, string json = null)
        {
            var request = new UnityWebRequest(url, method) { downloadHandler = new DownloadHandlerBuffer() };
            if (json != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            return request;
        }

        private static async Task<bool> SendActionAsync(Func<UnityWebRequest> factory, string action)
        {
            try { await ApiHttpClient.SendAsync(factory); return true; }
            catch (Exception ex) { Debug.LogError($"[FriendClient] {action} failed: {ex.Message}"); return false; }
        }
    }
}
