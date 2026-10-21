using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using PanicKitchen.Core;

namespace PanicKitchen.Menu.Data
{
    public class LobbyInviteData : Singleton<LobbyInviteData>
    {
        public const float InviteLifetimeSeconds = 30f;

        private readonly List<LobbyInviteDto> _invites = new();
        public List<LobbyInviteDto> Invites => _invites;

        public event Action OnInvitesChanged;

        public void AddRealtime(LobbyInviteDto dto, float lifetimeSeconds)
        {
            if (dto == null) return;
            dto.ExpireAtRealtime = Time.realtimeSinceStartup + (lifetimeSeconds > 0 ? lifetimeSeconds : InviteLifetimeSeconds);
            _invites.RemoveAll(x => x.InviteId == dto.InviteId);
            _invites.Insert(0, dto);
            OnInvitesChanged?.Invoke();
        }

        public void Remove(string inviteId)
        {
            if (string.IsNullOrEmpty(inviteId)) return;
            int removed = _invites.RemoveAll(x => x.InviteId == inviteId);
            if (removed > 0)
            {
                OnInvitesChanged?.Invoke();
            }
        }

        public float GetRemainingSeconds(LobbyInviteDto invite)
        {
            if (invite == null) return 0f;
            return Mathf.Max(0f, invite.ExpireAtRealtime - Time.realtimeSinceStartup);
        }

        public async Task<bool> RejectAsync(string inviteId)
        {
            var invite = _invites.Find(x => x.InviteId == inviteId);
            Remove(inviteId);
            if (invite != null && !string.IsNullOrEmpty(invite.SenderId))
            {
                return await LobbyApiClient.RejectInviteAsync(inviteId, invite.SenderId);
            }
            return await LobbyApiClient.DismissInviteAsync(inviteId);
        }

        public async Task<bool> ExpireAsync(string inviteId)
        {
            Remove(inviteId);
            return await LobbyApiClient.DismissInviteAsync(inviteId);
        }

        public async Task<bool> SendAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return false;
            string lobbyCode = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            if (string.IsNullOrEmpty(lobbyCode)) return false;

            var res = await LobbyApiClient.InvitePlayerAsync(userId, lobbyCode);
            return res != null;
        }

        public void Clear()
        {
            _invites.Clear();
            OnInvitesChanged?.Invoke();
        }
    }
}
