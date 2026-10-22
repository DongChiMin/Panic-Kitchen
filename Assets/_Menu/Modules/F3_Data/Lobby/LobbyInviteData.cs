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
        private readonly List<LobbyInviteDto> _invites = new();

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
            var existing = FindAnyObjectByType<LobbyInviteData>(FindObjectsInactive.Include);
            if (existing != null) return existing;
            if (!Application.isPlaying) return null;
            return new GameObject(nameof(LobbyInviteData)).AddComponent<LobbyInviteData>();
        }

        public new static LobbyInviteData Instance => EnsureInstance();

        public async Task RefreshAsync()
        {
            var hub = MenuRealtimeData.Instance?.HubClient;
            if (hub == null) return;
            if (!hub.IsConnected) await hub.ConnectAsync();
            var invites = await hub.GetPendingLobbyInvitesAsync();
            _invites.Clear();

            if (invites == null)
            {
                OnInvitesChanged?.Invoke();
                return;
            }

            foreach (var invite in invites)
                AddRealtime(invite, InviteLifetimeSeconds);

            if (invites.Count == 0)
                OnInvitesChanged?.Invoke();
        }

        public void ReplaceFromServer(IReadOnlyList<LobbyInviteDto> invites, float lifetimeSeconds)
        {
            _invites.Clear();
            if (invites != null)
                foreach (var invite in invites) AddRealtime(invite, lifetimeSeconds);
            if (invites == null || invites.Count == 0) OnInvitesChanged?.Invoke();
        }

        public void AddRealtime(LobbyInviteDto invite, float timeLife)
        {
            if (invite == null) return;
            invite.Normalize();
            if (string.IsNullOrEmpty(invite.InviteId)) return;

            int index = _invites.FindIndex(item => item.InviteId == invite.InviteId);
            if (index >= 0)
            {
                invite.ExpireAtRealtime = _invites[index].ExpireAtRealtime;
                _invites[index] = invite;
            }
            else
            {
                float remaining = Mathf.Max(0f, timeLife);
                if (DateTime.TryParse(invite.CreatedAt, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var createdAt))
                {
                    remaining = Mathf.Max(0f, remaining - (float)(DateTime.UtcNow - createdAt).TotalSeconds);
                }

                invite.ExpireAtRealtime = Time.realtimeSinceStartup + remaining;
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
            Remove(inviteId);
            var hub = MenuRealtimeData.Instance?.HubClient;
            if (hub != null) await hub.DismissLobbyInviteAsync(inviteId);
        }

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
