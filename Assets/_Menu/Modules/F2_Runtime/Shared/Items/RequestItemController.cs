using UnityEngine;
using UnityEngine.EventSystems;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Core;
using System;

namespace PanicKitchen.Menu.Runtime
{
    [RequireComponent(typeof(RequestItemView))]
    public class RequestItemController : MonoBehaviour, IPointerClickHandler, IPointerDownHandler
    {
        [SerializeField] private RequestItemView view;
        [SerializeField] private MenuPanelEvent profilePanelEvent;
        [SerializeField] private MenuPanelEvent friendPanelEvent;
        [SerializeField] private MenuPanelEvent menuPanelEvent;
        private ItemAvatarLoader _avatarLoader;

        public RequestItemView View => view;

        public event Action<RequestItemView> OnAvatarClicked;
        public event Action<RequestItemView> OnAcceptClicked;
        public event Action<RequestItemView> OnRejectClicked;

        public void OnPointerClick(PointerEventData eventData)
        {
        }

        public void OnPointerDown(PointerEventData eventData)
        {
        }

        private void Awake()
        {
            if (view == null) view = GetComponent<RequestItemView>();
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<RequestItemView>();
            if (view == null) return;

            if (view.Btn_Avatar != null) view.Btn_Avatar.onClick.AddListener(HandleAvatarClick);
            if (view.Btn_Accept != null) view.Btn_Accept.onClick.AddListener(HandleAcceptClick);
            if (view.Btn_Reject != null) view.Btn_Reject.onClick.AddListener(HandleRejectClick);
            if (view.Data != null)
            {
                _avatarLoader ??= new ItemAvatarLoader(view.Btn_Avatar != null ? view.Btn_Avatar.image : null);
                _avatarLoader.Load(view.Data.AvatarUrl, view.Data.UserId);
            }
        }

        private void OnDisable()
        {
            _avatarLoader?.Cancel();
            if (view == null) return;

            if (view.Btn_Avatar != null) view.Btn_Avatar.onClick.RemoveListener(HandleAvatarClick);
            if (view.Btn_Accept != null) view.Btn_Accept.onClick.RemoveListener(HandleAcceptClick);
            if (view.Btn_Reject != null) view.Btn_Reject.onClick.RemoveListener(HandleRejectClick);
        }

        public void Setup(FriendRequestDto data)
        {
            if (view == null) view = GetComponent<RequestItemView>();
            if (view != null) view.Bind(data);
            if (view?.Btn_Avatar != null)
            {
                _avatarLoader ??= new ItemAvatarLoader(view.Btn_Avatar.image);
                _avatarLoader.Load(data?.AvatarUrl, data?.UserId);
            }
        }

        private void HandleAvatarClick()
        {
            if (view != null && view.Data != null)
            {
                string userId = view.Data.UserId;
                var newPanel = GetComponentInParent<FriendPanelController>(true);
                var friend = GetComponentInParent<FriendController>(true);
                if (newPanel != null)
                    newPanel.Close(() => menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close,
                        onComplete: () => profilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open, targetUserId: userId)))));
                else if (friend != null)
                    friendPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () =>
                        menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () =>
                            profilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open, targetUserId: userId))))));
                else
                    profilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open, targetUserId: userId));
            }
            OnAvatarClicked?.Invoke(view);
        }

        private async void HandleAcceptClick()
        {
            if (view == null || view.Data == null) return;
            Debug.Log($"Accepting friend request from {view.Data.FullName} (RequestId: {view.Data.RequestId})");
            bool success = await FriendRequestData.Instance.AcceptAsync(view.Data.RequestId);
            if (success)
            {
                view.SetRequestStatus("Accepted");
                DongChiMin.Shared.ToastData.Success($"You are now friends with {view.Data.FullName}");
                OnAcceptClicked?.Invoke(view);
            }
        }

        private async void HandleRejectClick()
        {
            if (view == null || view.Data == null) return;
            Debug.Log($"Rejecting friend request from {view.Data.FullName} (RequestId: {view.Data.RequestId})");
            bool success = await FriendRequestData.Instance.RejectAsync(view.Data.RequestId);
            if (success)
            {
                view.SetRequestStatus("Rejected");
                DongChiMin.Shared.ToastData.Show("Friend request rejected");
                OnRejectClicked?.Invoke(view);
            }
        }
    }
}
