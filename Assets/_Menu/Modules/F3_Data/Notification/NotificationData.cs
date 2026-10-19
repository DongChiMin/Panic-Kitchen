using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using PanicKitchen.Core;
using PanicKitchen.Menu.Core;

namespace PanicKitchen.Menu.Data
{
    public class NotificationData : Singleton<NotificationData>
    {
        private readonly List<FriendRequestDto> _friendRequests = new();
        private readonly List<LobbyInviteDto> _lobbyInvites = new();
        private readonly SemaphoreSlim _joinQueue = new(1, 1);

        private int _newRequestCount;
        private int _totalPendingRequests;
        private int _newInviteCount;

        private PresenceHubClient _hubClient;

        public IReadOnlyList<FriendRequestDto> FriendRequests => _friendRequests;
        public IReadOnlyList<LobbyInviteDto> LobbyInvites => _lobbyInvites;

        public int NewRequestCount => _newRequestCount;
        public int TotalPendingRequests => _totalPendingRequests;
        public int NewInviteCount => _newInviteCount;
        public int TotalPendingInvites => _lobbyInvites.Count;

        public event Action OnFriendRequestsUpdated;
        public event Action OnLobbyInvitesUpdated;
        public event Action<int, int> OnRequestCountChanged; // (newCount, totalPending)
        public event Action<int> OnInviteCountChanged;       // (newCount)

        private static bool _isApplicationQuitting = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _isApplicationQuitting = false;
        }

        public static NotificationData EnsureInstance()
        {
            if (_isApplicationQuitting) return null;

            if (Singleton<NotificationData>.Instance == null)
            {
                var existing = FindAnyObjectByType<NotificationData>(FindObjectsInactive.Include);
                if (existing != null) return existing;

                if (!Application.isPlaying) return null;

                var go = new GameObject("NotificationData");
                return go.AddComponent<NotificationData>();
            }
            return Singleton<NotificationData>.Instance;
        }

        public new static NotificationData Instance => EnsureInstance();

        protected override void Awake()
        {
            _isApplicationQuitting = false;
            base.Awake();
            if (Singleton<NotificationData>.Instance == this)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
                InitPresenceClient();
            }
        }

        private void InitPresenceClient()
        {
            if (_hubClient != null)
            {
                _hubClient.Dispose();
                _hubClient = null;
            }

            _hubClient = new PresenceHubClient();
            _hubClient.OnReceiveFriendRequest += HandleReceiveFriendRequest;
            _hubClient.OnReceiveLobbyInvite += HandleReceiveLobbyInvite;

            if (!string.IsNullOrEmpty(UserSession.AccessToken))
            {
                _ = _hubClient.ConnectAsync();
            }
        }

        public void ReconnectPresence()
        {
            if (_hubClient != null)
            {
                _ = _hubClient.ConnectAsync();
            }
            else
            {
                InitPresenceClient();
            }
        }

        private void HandleReceiveFriendRequest(FriendRequestDto dto)
        {
            Debug.Log($"[NotificationData] Received Realtime Friend Request from {dto?.FullName}");
            AddRealtimeFriendRequest(dto);
        }

        private void HandleReceiveLobbyInvite(LobbyInviteDto dto)
        {
            Debug.Log($"[NotificationData] Received Realtime Lobby Invite from {dto?.SenderName} to room {dto?.LobbyCode}");
            AddLobbyInvite(dto);

            // InviteController consumes LobbyInviteData. Keep the legacy
            // notification hub and the active notification UI on the same store.
            if (dto != null)
                LobbyInviteData.Instance?.AddRealtime(dto, LobbyInviteData.InviteLifetimeSeconds);
        }

        public void ClearOnLogout()
        {
            _lobbyInvites.Clear();
            _friendRequests.Clear();
            _newInviteCount = 0;
            _newRequestCount = 0;
            _totalPendingRequests = 0;
            _hubClient?.Disconnect();
            OnLobbyInvitesUpdated?.Invoke();
            OnFriendRequestsUpdated?.Invoke();
            OnInviteCountChanged?.Invoke(0);
            OnRequestCountChanged?.Invoke(0, 0);
        }
        public async Task RefreshFriendRequestsAsync()
        {
            if (_hubClient != null && !_hubClient.IsConnected && !string.IsNullOrEmpty(UserSession.AccessToken))
            {
                ReconnectPresence();
            }

            var requests = await FriendClient.GetFriendRequestsAsync();
            _friendRequests.Clear();

            string userId = UserSession.UserId ?? "default";
            string key = $"FR_LastViewed_{userId}";
            DateTime lastViewed = DateTime.MinValue;
            if (DateTime.TryParse(PlayerPrefs.GetString(key, string.Empty), null, DateTimeStyles.RoundtripKind, out var parsed))
            {
                lastViewed = parsed;
            }

            _newRequestCount = 0;
            _totalPendingRequests = 0;

            if (requests != null)
            {
                foreach (var req in requests)
                {
                    _friendRequests.Add(req);
                    bool isPending = string.Equals(req.RequestStatus, "Pending", StringComparison.OrdinalIgnoreCase);
                    if (isPending)
                    {
                        _totalPendingRequests++;
                        if (DateTime.TryParse(req.CreateAt, null, DateTimeStyles.RoundtripKind, out var createTime))
                        {
                            if (createTime > lastViewed)
                            {
                                _newRequestCount++;
                            }
                        }
                    }
                }
            }

            OnFriendRequestsUpdated?.Invoke();
            OnRequestCountChanged?.Invoke(_newRequestCount, _totalPendingRequests);
        }

        public void MarkFriendRequestsAsViewed()
        {
            if (_newRequestCount <= 0) return;

            string userId = UserSession.UserId ?? "default";
            string key = $"FR_LastViewed_{userId}";
            PlayerPrefs.SetString(key, DateTime.UtcNow.ToString("o"));
            PlayerPrefs.Save();

            _newRequestCount = 0;
            OnRequestCountChanged?.Invoke(_newRequestCount, _totalPendingRequests);
        }

        public void AddRealtimeFriendRequest(FriendRequestDto req)
        {
            if (req == null) return;

            _totalPendingRequests++;
            _newRequestCount++;

            _friendRequests.Insert(0, req);

            OnFriendRequestsUpdated?.Invoke();
            OnRequestCountChanged?.Invoke(_newRequestCount, _totalPendingRequests);
        }

        public async Task<bool> AcceptFriendRequestAsync(string requestId)
        {
            bool success = await FriendClient.AcceptFriendRequestAsync(requestId);
            if (success)
            {
                var item = _friendRequests.Find(r => r.RequestId == requestId);
                if (item != null) item.RequestStatus = "Accepted";

                if (_totalPendingRequests > 0) _totalPendingRequests--;
                if (_newRequestCount > 0) _newRequestCount--;

                OnFriendRequestsUpdated?.Invoke();
                OnRequestCountChanged?.Invoke(_newRequestCount, _totalPendingRequests);
            }
            return success;
        }

        public async Task<bool> RejectFriendRequestAsync(string requestId)
        {
            bool success = await FriendClient.RejectFriendRequestAsync(requestId);
            if (success)
            {
                var item = _friendRequests.Find(r => r.RequestId == requestId);
                if (item != null) item.RequestStatus = "Rejected";

                if (_totalPendingRequests > 0) _totalPendingRequests--;
                if (_newRequestCount > 0) _newRequestCount--;

                OnFriendRequestsUpdated?.Invoke();
                OnRequestCountChanged?.Invoke(_newRequestCount, _totalPendingRequests);
            }
            return success;
        }

        public async Task<bool> SendFriendRequestAsync(string targetUserId)
        {
            return await FriendClient.SendFriendRequestAsync(targetUserId);
        }

        public async Task<bool> RemoveFriendAsync(string targetUserId)
        {
            return await FriendClient.RemoveFriendAsync(targetUserId);
        }

        public void MarkInvitesAsViewed()
        {
            if (_newInviteCount <= 0) return;
            _newInviteCount = 0;
            OnInviteCountChanged?.Invoke(_newInviteCount);
        }

        public async Task RefreshLobbyInvitesAsync()
        {
            if (_hubClient != null && !_hubClient.IsConnected && !string.IsNullOrEmpty(UserSession.AccessToken))
            {
                ReconnectPresence();
            }

            try
            {
                var serverInvites = await LobbyApiClient.GetPendingInvitesAsync();
                if (serverInvites != null && serverInvites.Count > 0)
                {
                    foreach (var inv in serverInvites)
                    {
                        AddLobbyInvite(inv);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[NotificationData] RefreshLobbyInvites error: {ex.Message}");
            }
        }

        public void AddLobbyInvite(LobbyInviteDto invite)
        {
            if (invite == null) return;
            invite.Normalize();

            // Kiểm tra xem đã có lời mời cùng mã phòng từ người này chưa
            int existingIndex = _lobbyInvites.FindIndex(i => 
                string.Equals(i.LobbyCode, invite.LobbyCode, StringComparison.OrdinalIgnoreCase) && 
                string.Equals(i.SenderId, invite.SenderId, StringComparison.OrdinalIgnoreCase));

            if (existingIndex >= 0)
            {
                _lobbyInvites[existingIndex] = invite;
            }
            else
            {
                _lobbyInvites.Insert(0, invite);
                _newInviteCount++;
            }

            Debug.Log($"[NotificationData] Lobby invite added! Room: {invite.LobbyCode}, Sender: {invite.SenderName}, Total: {_lobbyInvites.Count}");
            OnLobbyInvitesUpdated?.Invoke();
            OnInviteCountChanged?.Invoke(_newInviteCount);
        }

        public void RejectLobbyInvite(string inviteId)
        {
            int index = _lobbyInvites.FindIndex(i => i.InviteId == inviteId);
            if (index >= 0)
            {
                _lobbyInvites.RemoveAt(index);
                if (_newInviteCount > 0) _newInviteCount--;

                OnLobbyInvitesUpdated?.Invoke();
                OnInviteCountChanged?.Invoke(_newInviteCount);
            }
        }

        public async Task<bool> AcceptLobbyInviteAsync(LobbyInviteDto invite, Action<bool, string> onComplete = null)
        {
            if (invite == null)
            {
                onComplete?.Invoke(false, "Lời mời không hợp lệ.");
                return false;
            }

            // Sử dụng Hàng đợi (SemaphoreSlim) tránh tranh nhau vào phòng gây lỗi
            await _joinQueue.WaitAsync();
            try
            {
                Debug.Log($"[NotificationData] Processing Accept Lobby Invite for room {invite.LobbyCode}...");

                LobbyResponseDto lobby = null;
                try
                {
                    lobby = await LobbyApiClient.GetLobbyAsync(invite.LobbyCode);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[NotificationData] Check lobby error: {ex.Message}");
                }

                if (lobby == null)
                {
                    string msg = "Lobby not found or closed.        ";
                    Debug.LogWarning($"[NotificationData] {msg}");
                    RejectLobbyInvite(invite.InviteId);
                    onComplete?.Invoke(false, msg);
                    return false;
                }

                if (!string.Equals(lobby.Status, "Pending", StringComparison.OrdinalIgnoreCase))
                {
                    string msg = $"Lobby is not in Pending status ({lobby.Status}). Cannot join.";
                    Debug.LogWarning($"[NotificationData] {msg}");
                    RejectLobbyInvite(invite.InviteId);
                    onComplete?.Invoke(false, msg);
                    return false;
                }

                int memberCount = lobby.Members != null ? lobby.Members.Length : 0;
                if (memberCount >= 4 || (lobby.MaxPlayers > 0 && memberCount >= lobby.MaxPlayers))
                {
                    string msg = "Lobby is full (maximum 4 players). Cannot join.";
                    Debug.LogWarning($"[NotificationData] {msg}");
                    RejectLobbyInvite(invite.InviteId);
                    onComplete?.Invoke(false, msg);
                    return false;
                }

                Debug.Log($"[NotificationData] Conditions met ({memberCount}/4, Status: Pending). Joining lobby {invite.LobbyCode}...");
                RejectLobbyInvite(invite.InviteId);

                return await LobbyManager.JoinLobbyAsync(invite.LobbyCode, onComplete);
            }
            finally
            {
                _joinQueue.Release();
            }
        }

        public async Task<bool> SendLobbyInviteAsync(string targetUserId, string lobbyCode = null)
        {
            if (string.IsNullOrEmpty(targetUserId))
            {
                Debug.LogWarning("[NotificationData] TargetUserId is empty.");
                return false;
            }

            if (string.IsNullOrEmpty(lobbyCode))
            {
                lobbyCode = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            }

            if (string.IsNullOrEmpty(lobbyCode))
            {
                try
                {
                    var current = await LobbyApiClient.GetCurrentLobbyAsync();
                    if (current != null) lobbyCode = current.LobbyCode;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[NotificationData] GetCurrentLobbyAsync fallback failed: {ex.Message}");
                }
            }

            if (string.IsNullOrEmpty(lobbyCode))
            {
                Debug.LogWarning("[NotificationData] Cannot send invite: You are not currently in any lobby.");
                return false;
            }

            try
            {
                var result = await LobbyApiClient.InvitePlayerAsync(targetUserId, lobbyCode);
                Debug.Log($"[NotificationData] Invite sent successfully to {targetUserId} for room {lobbyCode}");
                return result != null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NotificationData] Send invite error: {ex.Message}");
                return false;
            }
        }

        private void OnApplicationQuit()
        {
            _isApplicationQuitting = true;
        }

        private void OnDestroy()
        {
            _isApplicationQuitting = true;
            _hubClient?.Dispose();
            _hubClient = null;
            _joinQueue?.Dispose();
        }
    }
}
