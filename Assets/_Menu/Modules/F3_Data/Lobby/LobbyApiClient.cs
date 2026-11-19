using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Menu.Data
{
    [Serializable] public class CreateLobbyRequestDto { public string RelayJoinCode; public int MaxPlayers = 4; }
    [Serializable] public class JoinLobbyRequestDto { public string LobbyCode; }
    [Serializable] public class SetMapRequestDto { public string SelectedMap; }

    [Serializable]
    public class LobbyResponseDto
    {
        public string LobbyCode;
        public string SessionId;
        public string RelayJoinCode;
        public string SelectedMap;
        public string Status;
        public int MaxPlayers;
        public LobbyMemberResponseDto[] Members;
    }

    [Serializable]
    public class LobbyMemberResponseDto
    {
        public string UserId;
        public string Username;
        public bool IsHost;
        public string JoinedAt;
    }

    [Serializable]
    public class LobbyInviteDto
    {
        public string InviteId;
        public string SenderId;
        public string SenderName;
        public string SenderAvatarUrl;
        public string LobbyCode;
        public string StatusLobby;
        public int CurrentMembers;
        public int MaxMembers;
        public string CreatedAt;
        /// <summary>true = người chơi xin vào phòng của mình (host xác nhận); SenderId/SenderName là người xin vào.</summary>
        public bool IsJoinRequest;
        public int LifetimeSeconds;
        [NonSerialized] public float ExpireAtRealtime;
        [NonSerialized] public float Lifetime;
        public void Normalize() { }
    }

    [Serializable]
    public class JoinRequestResultDto
    {
        public string RequestId;
        public bool Accepted;
        public string LobbyCode;
        public string Message;
    }

    public sealed class LobbyApiException : Exception
    {
        public long StatusCode { get; }
        public LobbyApiException(string message, long statusCode = 0) : base(message) => StatusCode = statusCode;
    }

    public static class LobbyApiClient
    {
        private static UnityWebRequest JsonRequest(string url, string method, object body = null)
        {
            var request = new UnityWebRequest(url, method) { downloadHandler = new DownloadHandlerBuffer() };
            if (body != null)
            {
                string json = body is string value
                    ? $"\"{value.Replace("\\", "\\\\").Replace("\"", "\\\"")}\""
                    : JsonUtility.ToJson(body);
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            return request;
        }

        private static async Task<string> SendAsync(Func<UnityWebRequest> requestFactory)
        {
            try { return await ApiHttpClient.SendAsync(requestFactory); }
            catch (ApiRequestException ex) { throw new LobbyApiException(ex.Message, ex.StatusCode); }
        }

        private static async Task<LobbyResponseDto> GetLobbyOrNullAsync(string url)
        {
            try { return JsonUtility.FromJson<LobbyResponseDto>(await SendAsync(() => UnityWebRequest.Get(url))); }
            catch (LobbyApiException) { throw; }
        }

        public static async Task<LobbyResponseDto> CreateLobbyAsync(string relayJoinCode, int maxPlayers = 4)
        {
            var json = await SendAsync(() => JsonRequest(ApiConfig.Lobby.Base, "POST", new CreateLobbyRequestDto
            {
                RelayJoinCode = relayJoinCode,
                MaxPlayers = maxPlayers
            }));
            return JsonUtility.FromJson<LobbyResponseDto>(json);
        }

        public static async Task<LobbyResponseDto> JoinLobbyAsync(string lobbyCode)
        {
            var json = await SendAsync(() => JsonRequest(ApiConfig.Lobby.Join, "POST", new JoinLobbyRequestDto { LobbyCode = lobbyCode }));
            return JsonUtility.FromJson<LobbyResponseDto>(json);
        }

        public static Task LeaveLobbyAsync(string lobbyCode) => SendAsync(() => JsonRequest($"{ApiConfig.Lobby.Base}/{lobbyCode}/leave", "POST"));
        public static Task ConfirmRecoveryAsync(string lobbyCode) => SendAsync(() => JsonRequest($"{ApiConfig.Lobby.Base}/{lobbyCode}/confirm-recovery", "POST"));
        public static Task CloseLobbyAsync(string lobbyCode) => SendAsync(() => JsonRequest($"{ApiConfig.Lobby.Base}/{lobbyCode}/close", "POST"));

        public static async Task HeartbeatAsync(string lobbyCode)
        {
            try { await SendAsync(() => JsonRequest($"{ApiConfig.Lobby.Base}/{lobbyCode}/heartbeat", "POST")); }
            catch (Exception ex) { Debug.LogWarning($"[LobbyApiClient] Heartbeat failed: {ex.Message}"); }
        }

        public static Task SetMapAsync(string lobbyCode, string selectedMap) =>
            SendAsync(() => JsonRequest($"{ApiConfig.Lobby.Base}/{lobbyCode}/map", "PUT", new SetMapRequestDto { SelectedMap = selectedMap }));

        /// <summary>
        /// Ván đã kết thúc (Return to Room): backend mở lại lobby (Playing → Pending) để host chọn
        /// map và start ván mới. Không có endpoint này thì mọi lần start thứ 2 đều bị từ chối với
        /// "Map selection is closed after the game starts."
        /// </summary>
        public static async Task EndGameAsync(string lobbyCode)
        {
            try { await SendAsync(() => JsonRequest($"{ApiConfig.Lobby.Base}/{lobbyCode}/end-game", "POST")); }
            catch (Exception ex) { Debug.LogWarning($"[LobbyApiClient] EndGame failed: {ex.Message}"); }
        }

        public static Task KickPlayerAsync(string lobbyCode, string targetUserId) =>
            SendAsync(() => JsonRequest($"{ApiConfig.Lobby.Base}/{lobbyCode}/kick", "POST", targetUserId));
        public static async Task<LobbyResponseDto> GetCurrentLobbyAsync()
        {
            try { return await GetLobbyOrNullAsync(ApiConfig.Lobby.Current); }
            catch (LobbyApiException ex) when (ex.StatusCode == 404) { return null; }
        }

        public static async Task<LobbyResponseDto> GetLobbyAsync(string lobbyCode)
        {
            try { return await GetLobbyOrNullAsync($"{ApiConfig.Lobby.Base}/{lobbyCode}"); }
            catch (LobbyApiException ex) when (ex.StatusCode == 404) { return null; }
        }
    }
}
