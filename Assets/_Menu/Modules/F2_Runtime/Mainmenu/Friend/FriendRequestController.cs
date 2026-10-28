using System.Collections.Generic;
using System.Threading.Tasks;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class FriendRequestController : FriendWidgetItemsController
    {
        private MenuRealtimeData realtime;

        public override void Show()
        {
            base.Show();
            FriendRequestData.Instance?.MarkAsViewed();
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
            var requests = await FriendClient.GetFriendRequestsAsync(searchQuery);
            if (!IsCurrent(requestVersion)) return;

            ReplaceItems();
            var seen = new HashSet<string>();
            foreach (var request in requests)
            {
                if (request == null || string.IsNullOrEmpty(request.RequestId) ||
                    !seen.Add(request.RequestId)) continue;

                var item = CreateItem();
                if (item == null) continue;
                var controller = item.GetComponent<RequestItemController>();
                if (controller != null) controller.Setup(request);
                else item.GetComponent<RequestItemView>()?.Bind(request);
            }
        }

        private void OnPresenceChanged(string _) => Refresh();
        private void OnRequestsChanged() => Refresh();
    }
}
