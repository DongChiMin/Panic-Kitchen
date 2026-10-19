using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Menu.Data
{
    [Serializable]
    public class CreateLobbyRequestDto
    {
        public string RelayJoinCode;
        public int MaxPlayers = 4;
    }

    [Serializable]
    public class JoinLobbyRequestDto
    {
        public string LobbyCode;
    }

    [Serializable]
    public class SetMapRequestDto
    {
        public string SelectedMap;
    }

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
    public class InvitePlayerRequestDto
    {
        public string TargetUserId;
        public string LobbyCode;
    }

    [Serializable]
    public class RejectLobbyInviteRequestDto
    {
        public string SenderId;
    }

    [Serializable]
    public class LobbyInviteDto
    {
        public string InviteId;
        public string SenderId;
        public string SenderName;
        public string LobbyCode;
        public string StatusLobby;
        public int CurrentMembers;
        public int MaxMembers;
        public string CreatedAt;
        [NonSerialized] public float ExpireAtRealtime;

        // Support camelCase from SignalR / JSON
        [SerializeField] private string inviteId;
        [SerializeField] private string senderId;
        [SerializeField] private string senderName;
        [SerializeField] private string lobbyCode;
        [SerializeField] private string statusLobby;
        [SerializeField] private int currentMembers;
        [SerializeField] private int maxMembers;
        [SerializeField] private string createdAt;

        public void Normalize()
        {
            if (string.IsNullOrEmpty(InviteId) && !string.IsNullOrEmpty(inviteId)) InviteId = inviteId;
            if (string.IsNullOrEmpty(SenderId) && !string.IsNullOrEmpty(senderId)) SenderId = senderId;
            if (string.IsNullOrEmpty(SenderName) && !string.IsNullOrEmpty(senderName)) SenderName = senderName;
            if (string.IsNullOrEmpty(LobbyCode) && !string.IsNullOrEmpty(lobbyCode)) LobbyCode = lobbyCode;
            if (string.IsNullOrEmpty(StatusLobby) && !string.IsNullOrEmpty(statusLobby)) StatusLobby = statusLobby;
            if (CurrentMembers == 0 && currentMembers != 0) CurrentMembers = currentMembers;
            if (MaxMembers == 0 && maxMembers != 0) MaxMembers = maxMembers;
            if (string.IsNullOrEmpty(CreatedAt) && !string.IsNullOrEmpty(createdAt)) CreatedAt = createdAt;
        }
    }

    public class LobbyApiException : Exception
    {
        public LobbyApiException(string message) : base(message) { }
    }

    public static class LobbyApiClient
    {
        private static void SetAuthHeader(UnityWebRequest request)
        {
            string token = UserSession.AccessToken;
            if (!string.IsNullOrEmpty(token))
                request.SetRequestHeader("Authorization", $"Bearer {token}");
        }

        private static string ToJson<T>(T obj) => JsonUtility.ToJson(obj);

        private static void ThrowIfError(UnityWebRequest request)
        {
            if (request.result != UnityWebRequest.Result.Success)
            {
                string rawBody = request.downloadHandler?.text;
                Debug.LogError($"[LobbyApiClient] {request.method} {request.url} failed ({request.responseCode}): {request.error} - {rawBody}");

                if (request.responseCode == 401)
                    throw new LobbyApiException("Phiên đăng nhập đã hết hạn (401 Unauthorized). Vui lòng đăng nhập lại.");

                if (request.responseCode == 404)
                    throw new LobbyApiException($"Không tìm thấy tài nguyên trên máy chủ (404 Not Found): {request.url}");

                string msg = !string.IsNullOrEmpty(request.error) ? request.error : "Lỗi kết nối máy chủ.";
                if (!string.IsNullOrEmpty(rawBody))
                {
                    try
                    {
                        var err = JsonUtility.FromJson<ErrorResponseDto>(rawBody);
                        if (err != null && !string.IsNullOrEmpty(err.Message))
                            msg = err.Message;
                    }
                    catch { }
                }
                throw new LobbyApiException(msg);
            }
        }

        public static async Task<LobbyResponseDto> CreateLobbyAsync(string relayJoinCode, int maxPlayers = 4)
        {
            var body = new CreateLobbyRequestDto { RelayJoinCode = relayJoinCode, MaxPlayers = maxPlayers };
            using var request = new UnityWebRequest(ApiConfig.Lobby.Base, "POST");
            request.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(ToJson(body)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            ThrowIfError(request);
            return JsonUtility.FromJson<LobbyResponseDto>(request.downloadHandler.text);
        }

        public static async Task<LobbyResponseDto> JoinLobbyAsync(string lobbyCode)
        {
            var body = new JoinLobbyRequestDto { LobbyCode = lobbyCode };
            using var request = new UnityWebRequest(ApiConfig.Lobby.Join, "POST");
            request.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(ToJson(body)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            ThrowIfError(request);
            return JsonUtility.FromJson<LobbyResponseDto>(request.downloadHandler.text);
        }

        public static async Task LeaveLobbyAsync(string lobbyCode)
        {
            using var request = new UnityWebRequest($"{ApiConfig.Lobby.Base}/{lobbyCode}/leave", "POST");
            request.downloadHandler = new DownloadHandlerBuffer();
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            ThrowIfError(request);
        }

        public static async Task CloseLobbyAsync(string lobbyCode)
        {
            using var request = new UnityWebRequest($"{ApiConfig.Lobby.Base}/{lobbyCode}/close", "POST");
            request.downloadHandler = new DownloadHandlerBuffer();
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            ThrowIfError(request);
        }

        public static async Task HeartbeatAsync(string lobbyCode)
        {
            using var request = new UnityWebRequest($"{ApiConfig.Lobby.Base}/{lobbyCode}/heartbeat", "POST");
            request.downloadHandler = new DownloadHandlerBuffer();
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();
        }

        public static async Task SetMapAsync(string lobbyCode, string selectedMap)
        {
            var body = new SetMapRequestDto { SelectedMap = selectedMap };
            using var request = new UnityWebRequest($"{ApiConfig.Lobby.Base}/{lobbyCode}/map", "PUT");
            request.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(ToJson(body)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            ThrowIfError(request);
        }

        public static async Task StartGameAsync(string lobbyCode)
        {
            using var request = new UnityWebRequest($"{ApiConfig.Lobby.Base}/{lobbyCode}/start", "POST");
            request.downloadHandler = new DownloadHandlerBuffer();
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            ThrowIfError(request);
        }

        public static async Task<LobbyResponseDto> GetCurrentLobbyAsync()
        {
            using var request = UnityWebRequest.Get(ApiConfig.Lobby.Current);
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.responseCode == 404) return null;
            ThrowIfError(request);
            return JsonUtility.FromJson<LobbyResponseDto>(request.downloadHandler.text);
        }

        public static async Task<LobbyResponseDto> GetLobbyAsync(string lobbyCode)
        {
            using var request = UnityWebRequest.Get($"{ApiConfig.Lobby.Base}/{lobbyCode}");
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.responseCode == 404) return null;
            ThrowIfError(request);
            return JsonUtility.FromJson<LobbyResponseDto>(request.downloadHandler.text);
        }

        public static async Task<LobbyInviteDto> InvitePlayerAsync(string targetUserId, string lobbyCode)
        {
            var body = new InvitePlayerRequestDto { TargetUserId = targetUserId, LobbyCode = lobbyCode };
            using var request = new UnityWebRequest(ApiConfig.Lobby.Invite, "POST");
            request.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(ToJson(body)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            ThrowIfError(request);
            var result = JsonUtility.FromJson<LobbyInviteDto>(request.downloadHandler.text);
            result?.Normalize();
            return result;
        }

        [Serializable]
        private class LobbyInviteListWrapper
        {
            public List<LobbyInviteDto> items;
        }

        public static async Task<List<LobbyInviteDto>> GetPendingInvitesAsync()
        {
            using var request = UnityWebRequest.Get(ApiConfig.Lobby.Invites);
            SetAuthHeader(request);

            var op = request.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (request.responseCode == 404) return new List<LobbyInviteDto>();
            ThrowIfError(request);

            string raw = request.downloadHandler?.text;
            if (string.IsNullOrEmpty(raw) || raw == "[]") return new List<LobbyInviteDto>();

            string wrapped = $"{{\"items\":{raw}}}";
            var list = JsonUtility.FromJson<LobbyInviteListWrapper>(wrapped)?.items ?? new List<LobbyInviteDto>();
            foreach (var item in list) item.Normalize();
            return list;
        }

        public static async Task<bool> DismissInviteAsync(string inviteId)
        {
            if (string.IsNullOrEmpty(inviteId)) return false;
            using var request = UnityWebRequest.Delete($"{ApiConfig.Lobby.Invites}/{inviteId}");
            SetAuthHeader(request);
            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();
            return request.result == UnityWebRequest.Result.Success;
        }

        public static async Task<bool> RejectInviteAsync(string inviteId, string senderId)
        {
            if (string.IsNullOrEmpty(inviteId) || string.IsNullOrEmpty(senderId)) return false;
            using var request = new UnityWebRequest($"{ApiConfig.Lobby.Invites}/{inviteId}/reject", "POST");
            string json = JsonUtility.ToJson(new RejectLobbyInviteRequestDto { SenderId = senderId });
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            SetAuthHeader(request);
            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();
            return request.result == UnityWebRequest.Result.Success;
        }
    }
}
