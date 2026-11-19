using System.Collections.Generic;
using System.Threading.Tasks;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class AddFriendController : FriendWidgetItemsController
    {
        private MenuRealtimeData realtime;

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
            var players = await FriendClient.SearchPlayersAsync(searchQuery, excludeFriends: true);
            if (!IsCurrent(requestVersion)) return;

            ReplaceItems();
            int rendered = 0;
            var seen = new HashSet<string>();
            foreach (var player in players)
            {
                if (player == null || string.IsNullOrEmpty(player.UserId) ||
                    player.UserId == UserSession.UserId || !seen.Add(player.UserId)) continue;

                FriendRequestData.Instance.SyncSentState(player.UserId, player.Relationship);
                var item = CreateItem();
                if (item == null) continue;
                rendered++;
                var controller = item.GetComponent<PlayerItemController>();
                if (controller != null) controller.Setup(player, PlayerItemMode.Other);
                else item.GetComponent<PlayerItemView>()?.Bind(player, PlayerItemMode.Other);
            }
            ReportEmpty(rendered == 0, "No players found");
        }

        private void OnPresenceChanged(string _) => Refresh();
        private void OnRequestsChanged() => Refresh();
    }
}
