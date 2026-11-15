using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class FriendPanelUIController : MonoBehaviour
    {
        [SerializeField] private FriendPanelView view;
        [SerializeField] private FriendPanelController controller;
        [SerializeField] private MenuPanelEvent panelEvent;
        private bool isOpen;
        public bool IsOpen => isOpen;
        private bool closing;
        private bool reopenAfterClose;
        private System.Action closeCallbacks;

        private void Awake()
        {
            if (view == null) view = GetComponent<FriendPanelView>();
            if (controller == null) controller = GetComponent<FriendPanelController>();
        }

        private void OnEnable()
        {
            panelEvent?.Register(OnPanelCommand);
            FriendRequestData.Instance.OnNewRequestCountChanged += OnRequestCountChanged;
            FriendRequestData.Instance.OnRequestsChanged += UpdateRequestBadges;
            FriendRequestData.Instance.OnNewFriendsChanged += UpdateNewFriendBadge;
            UpdateNewFriendBadge();
            UpdateRequestBadges();
            view.FriendListButton?.onClick.AddListener(OpenFriendList);
            view.AddFriendButton?.onClick.AddListener(OpenAddFriend);
            view.RequestButton?.onClick.AddListener(OpenRequest);
            view.ExitButton?.onClick.AddListener(controller.Exit);
        }

        private void OnDisable()
        {
            panelEvent?.Unregister(OnPanelCommand);
            if (FriendRequestData.Instance != null)
            {
                FriendRequestData.Instance.OnNewRequestCountChanged -= OnRequestCountChanged;
                FriendRequestData.Instance.OnRequestsChanged -= UpdateRequestBadges;
                FriendRequestData.Instance.OnNewFriendsChanged -= UpdateNewFriendBadge;
            }
            view.FriendListButton?.onClick.RemoveListener(OpenFriendList);
            view.AddFriendButton?.onClick.RemoveListener(OpenAddFriend);
            view.RequestButton?.onClick.RemoveListener(OpenRequest);
            view.ExitButton?.onClick.RemoveListener(controller.Exit);
        }

        private void OpenFriendList() => controller.ChangeTab(FriendWidgetMode.FriendList);
        private void OpenAddFriend() => controller.ChangeTab(FriendWidgetMode.AddFriend);
        private void OpenRequest() => controller.ChangeTab(FriendWidgetMode.Request);
        private void OnRequestCountChanged(int _) => UpdateRequestBadges();

        private void UpdateNewFriendBadge()
        {
            var data = FriendRequestData.Instance;
            if (view != null) view.SetNewFriendBadge(data != null && data.HasNewFriends);
        }

        private void UpdateRequestBadges()
        {
            var data = FriendRequestData.Instance;
            if (data == null || view == null) return;
            bool hasPending = false;
            foreach (var request in data.Requests)
            {
                if (request == null || !string.Equals(request.RequestStatus, "Pending", System.StringComparison.OrdinalIgnoreCase))
                    continue;
                hasPending = true;
                break;
            }
            view.SetRequestBadges(data.NewRequestCount > 0, hasPending);
        }

        private void OnPanelCommand(MenuPanelCommand command)
        {
            if (command.action == MenuPanelAction.Open)
            {
                if (closing)
                {
                    reopenAfterClose = true;
                    return;
                }
                if (isOpen)
                {
                    controller.ResetToDefault();
                    return;
                }
                isOpen = true;
                view.Show();
                controller.ResetToDefault();
            }
            else if (isOpen)
            {
                closeCallbacks += command.onComplete;
                if (closing) return;
                closing = true;
                // Panel mở ở tab Friend List nên đã thấy bạn mới: đóng panel thì tắt chấm đỏ.
                FriendRequestData.Instance?.MarkFriendsViewed();
                view.Hide(() =>
                {
                    isOpen = false;
                    closing = false;
                    var callbacks = closeCallbacks;
                    closeCallbacks = null;
                    callbacks?.Invoke();
                    if (reopenAfterClose)
                    {
                        reopenAfterClose = false;
                        panelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open));
                    }
                });
            }
            else command.onComplete?.Invoke();
        }
    }
}
