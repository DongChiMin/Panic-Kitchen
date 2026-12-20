using System;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using PanicKitchen.Core;
using PanicKitchen.Menu.Core;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    public class MenuRealtimeData : Singleton<MenuRealtimeData>
    {
        [SerializeField] private float inviteTimeLife = LobbyInviteData.InviteLifetimeSeconds;
        private PresenceHubClient _hubClient;
        private CancellationTokenSource _connectionLoopCancellation;
        private Task _connectionLoopTask;
        private static bool _isQuitting;
        private readonly ConcurrentQueue<Action> _mainThreadActions = new();
        private float _nextSessionCheck;
        private bool _checkingSession;

        public event Action<string> OnPresenceChanged;
        public event Action<FriendRequestDto> OnFriendRequestReceived;
        public event Action<LobbyInviteDto> OnLobbyInviteReceived;
        public event Action<string> OnLobbyGameStarted;
        public event Action<JoinRequestResultDto> OnJoinRequestResolved;
        public PresenceHubClient HubClient => _hubClient;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => _isQuitting = false;

        protected override void Awake()
        {
            base.Awake();
            if (Singleton<MenuRealtimeData>.Instance != this) return;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            _hubClient = new PresenceHubClient();
            UserSession.OnSessionRevoked += QueueRevokedSession;
            _hubClient.OnReceiveFriendRequest += HandleFriendRequest;
            _hubClient.OnFriendRequestAccepted += HandleFriendRequestAccepted;
            _hubClient.OnFriendRequestRejected += dto => { if (dto != null && LoggedIn) FriendRequestData.Instance?.HandleRequestRejected(dto.UserId); };
            _hubClient.OnFriendRequestCancelled += dto => { if (dto != null && LoggedIn) FriendRequestData.Instance?.HandleRequestCancelled(dto.RequestId, dto.UserId); };
            _hubClient.OnFriendRemoved += dto => { if (dto != null && LoggedIn) FriendRequestData.Instance?.HandleFriendRemoved(dto.UserId); };
            _hubClient.OnReceiveLobbyInvite += HandleLobbyInvite;
            _hubClient.OnReceiveJoinRequest += HandleJoinRequest;
            _hubClient.OnJoinRequestResolved += dto => OnJoinRequestResolved?.Invoke(dto);
            _hubClient.OnJoinRequestCancelled += id => { if (LoggedIn) LobbyInviteData.Instance?.Remove(id); };
            _hubClient.OnReceiveServerNotification += HandleServerNotification;
            _hubClient.OnUserIsOnline += HandlePresenceChanged;
            _hubClient.OnUserIsOffline += HandlePresenceChanged;
            _hubClient.OnUserStatusChanged += HandleStatusChanged;
            _hubClient.OnLobbyGameStarted += HandleLobbyGameStarted;
            _hubClient.OnPendingLobbyInvitesLoaded += HandlePendingInvitesLoaded;
            _hubClient.OnConnectionLost += HandleConnectionLost;
            _hubClient.OnConnectionRestored += HandleConnectionRestored;
            _hubClient.OnConnectionClosed += Connect;
            Connect();
        }

        private static bool LoggedIn => !string.IsNullOrEmpty(UserSession.AccessToken);

        public static MenuRealtimeData EnsureInstance()
        {
            if (_isQuitting || !Application.isPlaying) return null;
            if (Singleton<MenuRealtimeData>.Instance != null) return Singleton<MenuRealtimeData>.Instance;
            var existing = FindAnyObjectByType<MenuRealtimeData>(FindObjectsInactive.Include);
            if (existing != null) return existing;
            if (!Application.isPlaying) return null;
            return new GameObject(nameof(MenuRealtimeData)).AddComponent<MenuRealtimeData>();
        }

        public new static MenuRealtimeData Instance => EnsureInstance();

        private void Update()
        {
            _hubClient?.PumpEvents();
            while (_mainThreadActions.TryDequeue(out var action)) action();
            if (UserSession.IsLoggedIn && !_checkingSession && Time.unscaledTime >= _nextSessionCheck)
            {
                _nextSessionCheck = Time.unscaledTime + 15f;
                _ = CheckSessionAsync();
            }
        }

        private async Task CheckSessionAsync()
        {
            _checkingSession = true;
            try { await AccountClient.GetAccountAsync(); }
            catch (Exception) { /* Network failures are reported by ApiHttpClient. */ }
            finally { _checkingSession = false; }
        }

        private void QueueRevokedSession() => _mainThreadActions.Enqueue(HandleRevokedSession);

        private void HandleRevokedSession()
        {
            if (!UserSession.IsLoggedIn) return;
            ServerNotificationData.Instance?.Add(new ServerNotificationDto
            {
                Title = ServerNotificationTitle.SignedInElsewhere,
                Body = "Your account was signed in on another device. You have been signed out."
            });
            LobbyNetworkManager.Instance?.Shutdown();
            LobbyData.Instance?.Clear();
            UserSession.ClearSession();
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu_Scene");
        }

        public void Connect()
        {
            if (_hubClient == null || string.IsNullOrEmpty(UserSession.AccessToken) || _hubClient.IsConnected) return;
            if (_connectionLoopTask != null && !_connectionLoopTask.IsCompleted) return;
            _connectionLoopCancellation?.Dispose();
            _connectionLoopCancellation = new CancellationTokenSource();
            _connectionLoopTask = ConnectUntilAvailableAsync(_connectionLoopCancellation.Token);
        }

        public async Task<bool> RetryConnectionNowAsync()
        {
            if (_hubClient == null || string.IsNullOrEmpty(UserSession.AccessToken)) return false;
            if (_hubClient.IsConnected)
            {
                ServerNotificationData.Instance?.ReportPresenceRecovered();
                return true;
            }

            // ConnectAsync coexists with the background retry loop; its guard prevents duplicate starts.
            _ = _hubClient.ConnectAsync();
            for (var i = 0; i < 40; i++)
            {
                if (_hubClient.IsConnected)
                {
                    ServerNotificationData.Instance?.ReportPresenceRecovered();
                    return true;
                }
                if (string.IsNullOrEmpty(UserSession.AccessToken)) return false;
                await Task.Delay(250);
            }
            if (!_hubClient.IsConnected) return false;
            ServerNotificationData.Instance?.ReportPresenceRecovered();
            return true;
        }

        private async Task ConnectUntilAvailableAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested && !string.IsNullOrEmpty(UserSession.AccessToken))
                {
                    await _hubClient.ConnectAsync();
                    if (cancellationToken.IsCancellationRequested || _hubClient.IsConnected) return;
                    await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception exception)
            {
                Debug.LogWarning($"[MenuRealtimeData] Reconnect loop stopped: {exception.Message}");
            }
        }

        private void HandleConnectionLost()
        {
            if (!string.IsNullOrEmpty(UserSession.AccessToken))
                ServerNotificationData.Instance?.ReportPresenceFailure();
        }

        private void HandleConnectionRestored()
        {
            if (string.IsNullOrEmpty(UserSession.AccessToken)) return;
            ServerNotificationData.Instance?.ReportPresenceRecovered();
            // Các event bạn bè (lời mời, accept, hủy, xóa bạn) gửi lúc mất kết nối đã mất: đồng bộ lại từ server.
            var friends = FriendRequestData.Instance;
            if (friends == null) return;
            _ = friends.RefreshAsync();
            _ = friends.SyncNewFriendsAsync();
        }

        public void ClearOnLogout()
        {
            _connectionLoopCancellation?.Cancel();
            _connectionLoopTask = null;
            ServerNotificationData.Instance?.ResetConnectionState();
            FriendRequestData.Instance?.Clear();
            LobbyInviteData.Instance?.Clear();
            _hubClient?.Disconnect();
        }

        private void HandleFriendRequest(FriendRequestDto request)
        {
            if (string.IsNullOrEmpty(UserSession.AccessToken)) return;
            PanicKitchen.Feel.UiSfxEvents.Play(PanicKitchen.Feel.UiSfx.FriendNotify);
            OnFriendRequestReceived?.Invoke(request);
            FriendRequestData.Instance?.AddRealtime(request);
        }

        // Người mình đã gửi lời mời vừa đồng ý: báo toast + đánh dấu bạn mới (chấm đỏ nút Friend / tab Friend List).
        private void HandleFriendRequestAccepted(PlayerSearchResultDto friend)
        {
            if (string.IsNullOrEmpty(UserSession.AccessToken) || friend == null || string.IsNullOrEmpty(friend.UserId)) return;
            FriendRequestData.Instance?.AddNewFriend(friend.UserId);
            string name = string.IsNullOrEmpty(friend.FullName) ? "A player" : friend.FullName;
            DongChiMin.Shared.ToastData.Success($"{name} accepted your friend request!");
        }

        private void HandleLobbyInvite(LobbyInviteDto invite)
        {
            if (string.IsNullOrEmpty(UserSession.AccessToken)) return;
            PanicKitchen.Feel.UiSfxEvents.Play(PanicKitchen.Feel.UiSfx.FriendNotify);
            OnLobbyInviteReceived?.Invoke(invite);
            LobbyInviteData.Instance?.AddRealtime(invite, inviteTimeLife);
        }

        // Yêu cầu xin vào phòng hiển thị chung với lời mời (cùng cột thẻ), host Accept/Decline.
        private void HandleJoinRequest(LobbyInviteDto request)
        {
            if (string.IsNullOrEmpty(UserSession.AccessToken) || request == null) return;
            request.IsJoinRequest = true;
            PanicKitchen.Feel.UiSfxEvents.Play(PanicKitchen.Feel.UiSfx.FriendNotify); // cùng tiếng báo với lời mời vào phòng
            LobbyInviteData.Instance?.AddRealtime(request, request.LifetimeSeconds > 0 ? request.LifetimeSeconds : inviteTimeLife);
        }

        private void HandlePendingInvitesLoaded(System.Collections.Generic.IReadOnlyList<LobbyInviteDto> invites)
        {
            if (string.IsNullOrEmpty(UserSession.AccessToken)) return;
            LobbyInviteData.Instance?.ReplaceFromServer(invites, inviteTimeLife);
        }

        private void HandleLobbyGameStarted(string lobbyCode)
        {
            if (!string.IsNullOrEmpty(UserSession.AccessToken)) OnLobbyGameStarted?.Invoke(lobbyCode);
        }

        private void HandleServerNotification(ServerNotificationDto notification)
        {
            if (string.IsNullOrEmpty(UserSession.AccessToken)) return;
            ServerNotificationData.Instance?.Add(notification);
            if (notification.Title == ServerNotificationTitle.SignedInElsewhere)
            {
                LobbyNetworkManager.Instance?.Shutdown();
                LobbyData.Instance?.Clear();
                UserSession.ClearSession();
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu_Scene");
            }
        }

        private void HandlePresenceChanged(string userId) => OnPresenceChanged?.Invoke(userId);

        private void HandleStatusChanged(string userId, OnlineStatus status) => HandlePresenceChanged(userId);

        private void OnApplicationQuit()
        {
            _isQuitting = true;
            _connectionLoopCancellation?.Cancel();
            _hubClient?.Dispose();
            UserSession.OnSessionRevoked -= QueueRevokedSession;
        }

        private void OnDestroy()
        {
            if (Singleton<MenuRealtimeData>.Instance != this) return;
            _connectionLoopCancellation?.Cancel();
            _connectionLoopCancellation?.Dispose();
            _hubClient?.Dispose();
            _hubClient = null;
        }
    }
}
