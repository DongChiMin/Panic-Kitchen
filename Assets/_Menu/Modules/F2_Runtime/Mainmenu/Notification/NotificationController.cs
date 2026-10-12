using System;
using System.Threading.Tasks;
using UnityEngine;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class NotificationController : MonoBehaviour
    {
        [SerializeField] private NotificationView view;
        [SerializeField] private RequestController requestController;
        [SerializeField] private InviteController inviteController;

        private bool _isRequestTab = true;

        public NotificationView View => view;
        public RequestController RequestCtrl => requestController;
        public InviteController InviteCtrl => inviteController;

        private void Awake()
        {
            if (view == null) view = GetComponent<NotificationView>();
            if (requestController == null) requestController = GetComponentInChildren<RequestController>(true);
            if (inviteController == null) inviteController = GetComponentInChildren<InviteController>(true);

            if (view != null)
            {
                if (requestController != null && requestController.ContentContainer == null && view.Content_FriendRequest != null)
                {
                    requestController.ContentContainer = view.Content_FriendRequest;
                }
                if (inviteController != null && inviteController.ContentContainer == null && view.Content_InviteLobby != null)
                {
                    inviteController.ContentContainer = view.Content_InviteLobby;
                }
            }
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<NotificationView>();

            if (view != null)
            {
                if (view.Btn_Back != null) view.Btn_Back.onClick.AddListener(OnBackClicked);
                if (view.Btn_FriendRequest != null) view.Btn_FriendRequest.onClick.AddListener(OnFriendRequestTabClicked);
                if (view.Btn_InviteLobby != null) view.Btn_InviteLobby.onClick.AddListener(OnInviteLobbyTabClicked);
            }

            if (requestController != null)
                requestController.OnRequestCountChanged += HandleRequestCountChanged;

            if (inviteController != null)
                inviteController.OnInviteCountChanged += HandleInviteCountChanged;

            SetTab(true);
            RefreshNotifications();
        }

        private void OnDisable()
        {
            if (view != null)
            {
                if (view.Btn_Back != null) view.Btn_Back.onClick.RemoveListener(OnBackClicked);
                if (view.Btn_FriendRequest != null) view.Btn_FriendRequest.onClick.RemoveListener(OnFriendRequestTabClicked);
                if (view.Btn_InviteLobby != null) view.Btn_InviteLobby.onClick.RemoveListener(OnInviteLobbyTabClicked);
            }

            if (requestController != null)
                requestController.OnRequestCountChanged -= HandleRequestCountChanged;

            if (inviteController != null)
                inviteController.OnInviteCountChanged -= HandleInviteCountChanged;
        }

        public async void RefreshNotifications()
        {
            if (NotificationData.Instance != null)
            {
                NotificationData.Instance.ReconnectPresence();
            }

            if (requestController != null)
            {
                await requestController.RefreshRequestsAsync();
                if (_isRequestTab)
                {
                    requestController.MarkAsViewed();
                }
            }

            if (NotificationData.Instance != null)
            {
                await NotificationData.Instance.RefreshLobbyInvitesAsync();
            }

            if (inviteController != null)
            {
                inviteController.LoadInvites();
                if (!_isRequestTab)
                {
                    inviteController.MarkAsViewed();
                }
            }

            UpdateBadgeDisplay();
        }

        public async Task CheckNewNotificationsInBackground()
        {
            if (requestController != null)
            {
                await requestController.RefreshRequestsAsync();
            }

            if (NotificationData.Instance != null)
            {
                await NotificationData.Instance.RefreshLobbyInvitesAsync();
            }

            if (inviteController != null)
            {
                inviteController.LoadInvites();
            }

            UpdateBadgeDisplay();
        }

        public void SetTab(bool isRequest)
        {
            _isRequestTab = isRequest;
            if (view != null)
            {
                view.SetTab(_isRequestTab);
            }

            if (_isRequestTab && requestController != null)
            {
                requestController.MarkAsViewed();
            }
            else if (!_isRequestTab && inviteController != null)
            {
                inviteController.MarkAsViewed();
            }

            UpdateBadgeDisplay();
        }

        public void OnRealtimeRequestReceived(FriendRequestDto dto)
        {
            if (requestController != null)
            {
                requestController.AddRealtimeRequest(dto);
                if (gameObject.activeInHierarchy && _isRequestTab)
                {
                    requestController.MarkAsViewed();
                }
            }
            UpdateBadgeDisplay();
        }

        public void OnRealtimeInviteReceived(LobbyInviteDto dto = null)
        {
            if (dto != null && NotificationData.Instance != null)
            {
                NotificationData.Instance.AddLobbyInvite(dto);
            }
            if (inviteController != null)
            {
                if (gameObject.activeInHierarchy && !_isRequestTab)
                {
                    inviteController.MarkAsViewed();
                }
            }
            UpdateBadgeDisplay();
        }

        private void OnFriendRequestTabClicked()
        {
            SetTab(true);
        }

        private void OnInviteLobbyTabClicked()
        {
            SetTab(false);
        }

        private void OnBackClicked()
        {
            gameObject.SetActive(false);
        }

        private void HandleRequestCountChanged(int newCount, int totalPending)
        {
            UpdateBadgeDisplay();
        }

        private void HandleInviteCountChanged(int newCount)
        {
            UpdateBadgeDisplay();
        }

        private void UpdateBadgeDisplay()
        {
            if (view == null) return;

            int frCount = requestController != null ? requestController.NewRequestCount : 0;
            int ilCount = inviteController != null ? inviteController.NewInviteCount : 0;
            view.SetNewNotification(frCount, ilCount);
        }
    }
}
