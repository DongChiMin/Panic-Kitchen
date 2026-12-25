using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using PanicKitchen.Core;
using PanicKitchen.Menu.Core;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    public class LobbyInviteData : Singleton<LobbyInviteData>
    {
        public const float InviteLifetimeSeconds = 10f;
        private static bool _isQuitting;
        private readonly List<LobbyInviteDto> _invites = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _isQuitting = false;
            Application.quitting -= MarkQuitting;
            Application.quitting += MarkQuitting;
        }

        private static void MarkQuitting() => _isQuitting = true;

        public IReadOnlyList<LobbyInviteDto> Invites => _invites;
        public event Action OnInvitesChanged;

        protected override void Awake()
        {
            base.Awake();
            if (Singleton<LobbyInviteData>.Instance == this)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
                MenuRealtimeData.EnsureInstance();
            }
        }

        public static LobbyInviteData EnsureInstance()
        {
            if (Singleton<LobbyInviteData>.Instance != null) return Singleton<LobbyInviteData>.Instance;
            if (_isQuitting || !Application.isPlaying) return null;
            var existing = FindAnyObjectByType<LobbyInviteData>(FindObjectsInactive.Include);
            if (existing != null) return existing;
            return new GameObject(nameof(LobbyInviteData)).AddComponent<LobbyInviteData>();
        }

        public new static LobbyInviteData Instance => EnsureInstance();

        public async Task RefreshAsync()
        {
            var hub = MenuRealtimeData.Instance?.HubClient;
            if (hub == null) return;
            if (!hub.IsConnected) await hub.ConnectAsync();
            var invites = await hub.GetPendingLobbyInvitesAsync();
            _invites.RemoveAll(item => !item.IsJoinRequest); // giữ các yêu cầu xin vào đang chờ host

            if (invites == null)
            {
                OnInvitesChanged?.Invoke();
                return;
            }

            foreach (var invite in invites)
                AddRealtime(invite, InviteLifetimeSeconds, true);

            if (invites.Count == 0)
                OnInvitesChanged?.Invoke();
        }

        public void ReplaceFromServer(IReadOnlyList<LobbyInviteDto> invites, float lifetimeSeconds)
        {
            _invites.RemoveAll(item => !item.IsJoinRequest);
            if (invites != null)
                foreach (var invite in invites) AddRealtime(invite, lifetimeSeconds, true);
            if (invites == null || invites.Count == 0) OnInvitesChanged?.Invoke();
        }

        /// <param name="compensateLatency">Chỉ bật khi nạp lại invite đã tạo từ trước (reconnect): trừ thời gian đã trôi theo CreatedAt.
        /// Invite vừa push về thì giữ đủ thời gian, tránh lệch đồng hồ client/server làm thanh ngắn bất thường.</param>
        public void AddRealtime(LobbyInviteDto invite, float timeLife, bool compensateLatency = false)
        {
            if (invite == null) return;
            invite.Normalize();
            if (string.IsNullOrEmpty(invite.InviteId)) return;

            // Cùng một người mời lại vào cùng phòng => thay lời mời cũ bằng lời mời mới (không tạo thẻ trùng).
            _invites.RemoveAll(item => item.InviteId != invite.InviteId && item.SenderId == invite.SenderId && item.LobbyCode == invite.LobbyCode && item.IsJoinRequest == invite.IsJoinRequest);

            int index = _invites.FindIndex(item => item.InviteId == invite.InviteId);
            if (index >= 0)
            {
                invite.ExpireAtRealtime = _invites[index].ExpireAtRealtime;
                invite.Lifetime = _invites[index].Lifetime;
                _invites[index] = invite;
            }
            else
            {
                float remaining = Mathf.Max(0f, timeLife);
                if (compensateLatency && DateTime.TryParse(invite.CreatedAt, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var createdAt))
                {
                    float elapsed = Mathf.Clamp((float)(DateTime.UtcNow - createdAt).TotalSeconds, 0f, Mathf.Max(0f, timeLife - 1f));
                    remaining -= elapsed;
                }

                invite.ExpireAtRealtime = Time.realtimeSinceStartup + remaining;
                invite.Lifetime = Mathf.Max(1f, timeLife);
                _invites.Insert(0, invite);
            }
            OnInvitesChanged?.Invoke();
        }

        public float GetRemainingSeconds(LobbyInviteDto invite) =>
            invite == null ? 0f : Mathf.Max(0f, invite.ExpireAtRealtime - Time.realtimeSinceStartup);

        public void Remove(string inviteId)
        {
            if (string.IsNullOrEmpty(inviteId)) return;
            if (_invites.RemoveAll(item => item.InviteId == inviteId) > 0) OnInvitesChanged?.Invoke();
        }

        public async Task ExpireAsync(string inviteId)
        {
            var entry = _invites.Find(item => item.InviteId == inviteId);
            Remove(inviteId);
            if (entry != null && entry.IsJoinRequest) return; // yêu cầu xin vào tự hết hạn phía server
            var hub = MenuRealtimeData.Instance?.HubClient;
            if (hub != null) await hub.DismissLobbyInviteAsync(inviteId);
        }

        /// <summary>Host trả lời yêu cầu xin vào phòng (Accept/Decline) rồi gỡ thẻ. Trả null khi thành công, ngược lại là lý do lỗi.</summary>
        public async Task<string> RespondJoinRequestAsync(string requestId, bool accept)
        {
            var request = _invites.Find(item => item.InviteId == requestId);
            Remove(requestId);
            var hub = MenuRealtimeData.Instance?.HubClient;
            string error = hub != null ? await hub.RespondJoinRequestAsync(requestId, accept) : "You're offline. Check your connection and try again.";
            if (error == null && accept && request != null) OnJoinRequestAccepted?.Invoke(request);
            return error;
        }

        /// <summary>Host vừa đồng ý một yêu cầu xin vào: lobby dùng để đánh dấu một slot đang chờ đúng người chơi đó vào.</summary>
        public event Action<LobbyInviteDto> OnJoinRequestAccepted;

        public async Task RejectAsync(string inviteId)
        {
            var invite = _invites.Find(item => item.InviteId == inviteId);
            Remove(inviteId);
            var hub = MenuRealtimeData.Instance?.HubClient;
            if (hub != null) await hub.RejectLobbyInviteAsync(inviteId);
        }

        public async Task<bool> SendAsync(string targetUserId, string lobbyCode = null)
        {
            if (string.IsNullOrEmpty(targetUserId)) return false;
            if (string.IsNullOrEmpty(lobbyCode))
                lobbyCode = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;

            if (string.IsNullOrEmpty(lobbyCode))
            {
                Debug.LogWarning("[LobbyInviteData] Cannot resolve current lobby.");
                return false;
            }

            if (string.IsNullOrEmpty(lobbyCode)) return false;

            try
            {
                var hub = MenuRealtimeData.Instance?.HubClient;
                if (hub == null)
                {
                    Debug.LogWarning("[LobbyInviteData] SignalR connection is unavailable.");
                    return false;
                }
                if (!hub.IsConnected) await hub.ConnectAsync();
                return await hub.InvitePlayerAsync(targetUserId, lobbyCode) != null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[LobbyInviteData] Cannot send invite: {exception.Message}");
                DongChiMin.Shared.ToastData.Error(exception.Message); // lý do từ server: offline, phòng đầy, đã ở trong phòng...
                return false;
            }
        }

        public void Clear()
        {
            if (_invites.Count == 0) return;
            _invites.Clear();
            OnInvitesChanged?.Invoke();
        }
    }
}
