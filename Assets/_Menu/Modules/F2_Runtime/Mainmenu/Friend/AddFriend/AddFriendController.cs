using System.Collections.Generic;
using System.Threading.Tasks;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class AddFriendController : FriendWidgetItemsController
    {
        // Không nghe OnPresenceChanged nữa: tab này không hiện trạng thái online của người lạ,
        // tải lại theo mỗi lần ai đó online/offline chỉ tốn query.
        protected override void OnEnable()
        {
            base.OnEnable();
            FriendRequestData.Instance.OnRequestsChanged += OnRequestsChanged;
        }

        protected override void OnDisable()
        {
            if (FriendRequestData.Instance != null)
                FriendRequestData.Instance.OnRequestsChanged -= OnRequestsChanged;
            base.OnDisable();
        }

        protected override async Task LoadAndRenderAsync(string searchQuery, int requestVersion)
        {
            var players = await FriendClient.SearchPlayersAsync(searchQuery);
            if (!IsCurrent(requestVersion)) return;

            ReplaceItems();
            int rendered = 0;
            var seen = new HashSet<string>();
            foreach (var player in players)
            {
                if (player == null || string.IsNullOrEmpty(player.UserId) ||
                    player.UserId == UserSession.UserId || !seen.Add(player.UserId)) continue;
                if (string.Equals(player.Relationship, FriendRelationshipNames.Friend, System.StringComparison.OrdinalIgnoreCase)) continue;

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

        private void OnRequestsChanged() => Refresh();
    }
}
