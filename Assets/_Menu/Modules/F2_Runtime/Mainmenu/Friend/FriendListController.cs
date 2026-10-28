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
        }

        protected override void OnDisable()
        {
            if (realtime != null) realtime.OnPresenceChanged -= OnPresenceChanged;
            realtime = null;
            if (FriendRequestData.Instance != null)
                FriendRequestData.Instance.OnRequestsChanged -= OnRequestsChanged;
            base.OnDisable();
        }

        protected override async Task LoadAndRenderAsync(string searchQuery, int requestVersion)
        {
            var friends = await FriendClient.GetFriendsAsync(searchQuery);
            if (!IsCurrent(requestVersion)) return;

            ReplaceItems();
            var seen = new HashSet<string>();
            foreach (var player in friends)
            {
                if (player == null || string.IsNullOrEmpty(player.UserId) ||
                    player.UserId == UserSession.UserId || !seen.Add(player.UserId) ||
                    !string.Equals(player.Relationship, "Friend", StringComparison.OrdinalIgnoreCase)) continue;
                var item = CreateItem();
                if (item == null) continue;
                var controller = item.GetComponent<PlayerItemController>();
                if (controller != null) controller.Setup(player, PlayerItemMode.Friend);
                else item.GetComponent<PlayerItemView>()?.Bind(player, PlayerItemMode.Friend);
            }
        }

        private void OnPresenceChanged(string _) => Refresh();
        private void OnRequestsChanged() => Refresh();
    }
}
