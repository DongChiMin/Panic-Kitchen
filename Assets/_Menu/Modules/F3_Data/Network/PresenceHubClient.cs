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

        public bool IsConnected => _connection.State == HubConnectionState.Connected;

        public event Action<FriendRequestDto> OnReceiveFriendRequest;
        public event Action<LobbyInviteDto> OnReceiveLobbyInvite;
        public event Action<IReadOnlyList<LobbyInviteDto>> OnPendingLobbyInvitesLoaded;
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
            _connection.On<LobbyInviteDto>("ReceiveLobbyInvite", dto => Dispatch(() => OnReceiveLobbyInvite?.Invoke(dto)));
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
                        Debug.Log("[PresenceHubClient] Connected to SignalR presence hub.");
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
            if (!IsConnected || !Guid.TryParse(targetUserId, out var targetId)) return null;
            try { return await _connection.InvokeAsync<LobbyInviteDto>("InvitePlayer", targetId, lobbyCode); }
            catch (Exception ex) { Debug.LogWarning($"[PresenceHubClient] Invite failed: {ex.Message}"); return null; }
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
