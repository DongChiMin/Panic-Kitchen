using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.SignalR.Client;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    /// <summary>Unity adapter around Microsoft's SignalR client for the authenticated presence hub.</summary>
    public sealed class PresenceHubClient : IDisposable
    {
        private readonly HubConnection _connection;
        private readonly ConcurrentQueue<Action> _pendingMainThreadActions = new();
        private bool _connectInProgress;
        private volatile bool _stopRequested;
        private volatile bool _disposed;
        private const double RequestTimeoutSeconds = 15;

        public bool IsConnected => _connection.State == HubConnectionState.Connected;

        public event Action<FriendRequestDto> OnReceiveFriendRequest;
        public event Action<PlayerSearchResultDto> OnFriendRequestAccepted;
        public event Action<FriendEventDto> OnFriendRequestRejected;
        public event Action<FriendEventDto> OnFriendRequestCancelled;
        public event Action<FriendEventDto> OnFriendRemoved;
        public event Action<LobbyInviteDto> OnReceiveLobbyInvite;
        public event Action<IReadOnlyList<LobbyInviteDto>> OnPendingLobbyInvitesLoaded;
        public event Action<LobbyInviteDto> OnReceiveJoinRequest;
        public event Action<JoinRequestResultDto> OnJoinRequestResolved;
        public event Action<string> OnJoinRequestCancelled;
        public event Action<ServerNotificationDto> OnReceiveServerNotification;
        public event Action<string> OnUserIsOnline;
        public event Action<string> OnUserIsOffline;
        public event Action<string, OnlineStatus> OnUserStatusChanged;
        public event Action<string> OnLobbyGameStarted;
        public event Action OnConnectionLost;
        public event Action OnConnectionRestored;
        public event Action OnConnectionClosed;

        public PresenceHubClient()
        {
            _connection = new HubConnectionBuilder()
                .WithUrl(ApiConfig.Hubs.Presence, options =>
                {
                    options.Transports = HttpTransportType.WebSockets;
                    options.AccessTokenProvider = () => Task.FromResult(UserSession.AccessToken);
                })
                .WithAutomaticReconnect()
                .AddJsonProtocol(options => options.PayloadSerializerOptions.IncludeFields = true)
                .Build();

            _connection.On<FriendRequestDto>("ReceiveFriendRequest", dto => Dispatch(() => OnReceiveFriendRequest?.Invoke(dto)));
            _connection.On<PlayerSearchResultDto>("FriendRequestAccepted", dto => Dispatch(() => OnFriendRequestAccepted?.Invoke(dto)));
            _connection.On<FriendEventDto>("FriendRequestRejected", dto => Dispatch(() => OnFriendRequestRejected?.Invoke(dto)));
            _connection.On<FriendEventDto>("FriendRequestCancelled", dto => Dispatch(() => OnFriendRequestCancelled?.Invoke(dto)));
            _connection.On<FriendEventDto>("FriendRemoved", dto => Dispatch(() => OnFriendRemoved?.Invoke(dto)));
            _connection.On<LobbyInviteDto>("ReceiveLobbyInvite", dto => Dispatch(() => OnReceiveLobbyInvite?.Invoke(dto)));
            _connection.On<LobbyInviteDto>("ReceiveJoinRequest", dto => Dispatch(() => OnReceiveJoinRequest?.Invoke(dto)));
            _connection.On<JoinRequestResultDto>("JoinRequestResolved", dto => Dispatch(() => OnJoinRequestResolved?.Invoke(dto)));
            _connection.On<FriendEventDto>("JoinRequestCancelled", dto => Dispatch(() => OnJoinRequestCancelled?.Invoke(dto?.RequestId)));
            _connection.On<ServerNotificationDto>("ReceiveServerNotification", dto => Dispatch(() => OnReceiveServerNotification?.Invoke(dto)));
            _connection.On<string>("UserIsOnline", id => Dispatch(() => OnUserIsOnline?.Invoke(id)));
            _connection.On<string>("UserIsOffline", id => Dispatch(() => OnUserIsOffline?.Invoke(id)));
            _connection.On<string, OnlineStatus>("UserStatusChanged", (id, status) => Dispatch(() => OnUserStatusChanged?.Invoke(id, status)));
            _connection.On<string>("LobbyGameStarted", code => Dispatch(() => OnLobbyGameStarted?.Invoke(code)));
            _connection.Reconnected += _ =>
            {
                Dispatch(() => OnConnectionRestored?.Invoke());
                return LoadPendingInvitesAfterConnectAsync();
            };
            _connection.Reconnecting += async _ =>
            {
                Dispatch(() => OnConnectionLost?.Invoke());
                if (!string.IsNullOrEmpty(UserSession.RefreshToken))
                    await UserSession.TryRefreshAsync();
            };
            _connection.Closed += _ =>
            {
                Debug.LogWarning("[PresenceHubClient] SignalR connection closed.");
                if (!_stopRequested && !_disposed)
                    Dispatch(() =>
                    {
                        OnConnectionLost?.Invoke();
                        OnConnectionClosed?.Invoke();
                    });
                return Task.CompletedTask;
            };
        }

        public async Task ConnectAsync()
        {
            if (_disposed || _connection.State != HubConnectionState.Disconnected || _connectInProgress || string.IsNullOrEmpty(UserSession.AccessToken)) return;
            _stopRequested = false;
            _connectInProgress = true;
            try
            {
                var delays = new[] { 0, 1, 3 };
                Exception lastError = null;
                foreach (var delay in delays)
                {
                    if (delay > 0) await Task.Delay(TimeSpan.FromSeconds(delay));
                    if (_stopRequested || _disposed || string.IsNullOrEmpty(UserSession.AccessToken)) return;
                    try
                    {
                        await _connection.StartAsync();
                        if (_stopRequested || _disposed || string.IsNullOrEmpty(UserSession.AccessToken))
                        {
                            await DisconnectAsync();
                            return;
                        }
                        Dispatch(() => OnConnectionRestored?.Invoke());
                        await LoadPendingInvitesAfterConnectAsync();
                        return;
                    }
                    catch (Exception ex) { lastError = ex; }
                }
                throw lastError ?? new InvalidOperationException("SignalR connection failed.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PresenceHubClient] SignalR connect failed: {ex.Message}");
                if (!_stopRequested && !_disposed)
                    Dispatch(() => OnConnectionLost?.Invoke());
            }
            finally
            {
                _connectInProgress = false;
            }
        }

        private async Task LoadPendingInvitesAfterConnectAsync()
        {
            if (!IsConnected) return;
            try
            {
                var invites = await _connection.InvokeAsync<List<LobbyInviteDto>>("GetPendingLobbyInvites");
                Dispatch(() => OnPendingLobbyInvitesLoaded?.Invoke(invites ?? new List<LobbyInviteDto>()));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PresenceHubClient] Could not restore pending invites: {ex.Message}");
            }
        }

        public Task<List<LobbyInviteDto>> GetPendingLobbyInvitesAsync() =>
            IsConnected ? _connection.InvokeAsync<List<LobbyInviteDto>>("GetPendingLobbyInvites") : Task.FromResult(new List<LobbyInviteDto>());

        private void Dispatch(Action action)
        {
            if (!_disposed) _pendingMainThreadActions.Enqueue(action);
        }

        public void PumpEvents()
        {
            while (_pendingMainThreadActions.TryDequeue(out var action))
                action();
        }

        public Task SendUpdateStatusAsync(OnlineStatus status, string roomId = null) =>
            IsConnected ? _connection.InvokeAsync("UpdateStatus", (int)status, roomId) : Task.CompletedTask;

        public async Task<LobbyInviteDto> InvitePlayerAsync(string targetUserId, string lobbyCode)
        {
            if (!IsConnected) throw new InvalidOperationException("You're offline. Check your connection and try again.");
            if (!Guid.TryParse(targetUserId, out var targetId)) return null;
            try { return await _connection.InvokeAsync<LobbyInviteDto>("InvitePlayer", targetId, lobbyCode); }
            catch (Exception ex) { throw new InvalidOperationException(ExtractHubMessage(ex)); }
        }

        /// <summary>Gửi yêu cầu xin vào phòng tới host. Ném <see cref="InvalidOperationException"/> kèm lý do dễ hiểu khi bị từ chối ngay.</summary>
        public async Task<LobbyInviteDto> RequestJoinLobbyAsync(string lobbyCode)
        {
            if (!IsConnected) throw new InvalidOperationException("You're offline. Check your connection and try again.");
            using var timeout = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(RequestTimeoutSeconds));
            try { return await _connection.InvokeAsync<LobbyInviteDto>("RequestJoinLobby", lobbyCode, timeout.Token); }
            catch (Exception ex) { throw new InvalidOperationException(ExtractHubMessage(ex)); }
        }

        /// <summary>Host trả lời yêu cầu xin vào. Trả null khi thành công, ngược lại là lý do để hiện cho host (vd người xin đã offline).</summary>
        public async Task<string> RespondJoinRequestAsync(string requestId, bool accept)
        {
            if (!IsConnected) return "You're offline. Check your connection and try again.";
            if (string.IsNullOrWhiteSpace(requestId)) return "This join request is no longer available.";
            using var timeout = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(RequestTimeoutSeconds));
            try { await _connection.InvokeAsync("RespondJoinRequest", requestId, accept, timeout.Token); return null; }
            catch (Exception ex)
            {
                string reason = ExtractHubMessage(ex);
                Debug.LogWarning($"[PresenceHubClient] RespondJoinRequest failed: {reason}");
                return reason;
            }
        }

        public async Task<bool> CancelJoinRequestAsync(string requestId) =>
            await InvokeInviteActionAsync("CancelJoinRequest", requestId);

        // SignalR bọc lỗi dạng "An unexpected error occurred invoking 'X' on the server. HubException: <message>".
        private static string ExtractHubMessage(Exception ex)
        {
            const string marker = "HubException:";
            string text = ex.Message ?? string.Empty;
            int index = text.IndexOf(marker, StringComparison.Ordinal);
            if (index >= 0) return text.Substring(index + marker.Length).Trim();
            return "Couldn't reach the server. Please try again.";
        }

        public async Task<bool> DismissLobbyInviteAsync(string inviteId) =>
            await InvokeInviteActionAsync("DismissLobbyInvite", inviteId);

        public async Task<bool> RejectLobbyInviteAsync(string inviteId) =>
            await InvokeInviteActionAsync("RejectLobbyInvite", inviteId);

        private async Task<bool> InvokeInviteActionAsync(string method, string inviteId)
        {
            if (!IsConnected || string.IsNullOrWhiteSpace(inviteId)) return false;
            try { await _connection.InvokeAsync(method, inviteId); return true; }
            catch (Exception ex) { Debug.LogWarning($"[PresenceHubClient] {method} failed: {ex.Message}"); return false; }
        }

        public async Task SetLobbyReadyAsync(string lobbyCode, bool isReady)
        {
            if (IsConnected) await _connection.InvokeAsync("SetLobbyReady", lobbyCode, isReady);
        }

        public async Task StartLobbyGameAsync(string lobbyCode)
        {
            if (!IsConnected) throw new InvalidOperationException("Presence hub is disconnected.");
            await _connection.InvokeAsync("StartLobbyGame", lobbyCode);
        }

        public async Task DisconnectAsync()
        {
            _stopRequested = true;
            if (_connection.State != HubConnectionState.Disconnected)
            {
                try { await _connection.StopAsync(); }
                catch (Exception ex) { Debug.LogWarning($"[PresenceHubClient] SignalR stop failed: {ex.Message}"); }
            }
        }

        public void Disconnect() => _ = DisconnectAsync();

        public void Dispose() => _ = DisposeAsync();

        private async Task DisposeAsync()
        {
            if (_disposed) return;
            _disposed = true;
            await DisconnectAsync();
            await _connection.DisposeAsync();
        }
    }
}
