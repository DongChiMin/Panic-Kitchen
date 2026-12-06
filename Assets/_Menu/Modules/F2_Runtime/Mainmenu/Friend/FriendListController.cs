using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class FriendListController : FriendWidgetItemsController
    {
        [SerializeField] private bool onlyFriendsInLobby;
        private MenuRealtimeData realtime;

        public override void Show()
        {
            base.Show();
            foreach (var item in Items)
                if (item != null) item.GetComponent<PlayerItemView>()?.RefreshContext();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            realtime = MenuRealtimeData.Instance;
            if (realtime != null) realtime.OnPresenceChanged += OnPresenceChanged;
            FriendRequestData.Instance.OnRequestsChanged += OnRequestsChanged;
            FriendRequestData.Instance.OnNewFriendsChanged += OnRequestsChanged; // có bạn mới => tải lại danh sách
        }

        protected override void OnDisable()
        {
            if (realtime != null) realtime.OnPresenceChanged -= OnPresenceChanged;
            realtime = null;
            if (FriendRequestData.Instance != null)
            {
                FriendRequestData.Instance.OnRequestsChanged -= OnRequestsChanged;
                FriendRequestData.Instance.OnNewFriendsChanged -= OnRequestsChanged;
            }
            base.OnDisable();
        }

        protected override async Task LoadAndRenderAsync(string searchQuery, int requestVersion)
        {
            var friends = await FriendClient.GetFriendsAsync(searchQuery);
            if (!IsCurrent(requestVersion)) return;

            ReplaceItems();
            int rendered = 0;
            var seen = new HashSet<string>();
            foreach (var player in friends)
            {
                if (player == null || string.IsNullOrEmpty(player.UserId) ||
                    player.UserId == UserSession.UserId || !seen.Add(player.UserId) ||
                    !string.Equals(player.Relationship, "Friend", StringComparison.OrdinalIgnoreCase)) continue;
                if (onlyFriendsInLobby && !IsJoinable(player)) continue;
                var item = CreateItem();
                if (item == null) continue;
                rendered++;
                var controller = item.GetComponent<PlayerItemController>();
                if (controller != null) controller.Setup(player, PlayerItemMode.Friend);
                else item.GetComponent<PlayerItemView>()?.Bind(player, PlayerItemMode.Friend);
            }
            ReportEmpty(rendered == 0, onlyFriendsInLobby ? "No friend is in a lobby right now" : "No friends yet");
        }

        private static bool IsJoinable(PlayerSearchResultDto player) =>
            player.ParsedStatus == OnlineStatus.InLobby && !string.IsNullOrEmpty(player.CurrentRoomId) &&
            !string.Equals(player.CurrentRoomId, LobbyData.Instance.LobbyCode, StringComparison.OrdinalIgnoreCase);

        private void OnPresenceChanged(string _) => Refresh();
        private void OnRequestsChanged() => Refresh();
    }
}
