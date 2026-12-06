using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Core;
using System;
using System.Collections;

namespace PanicKitchen.Menu.Runtime
{
    [RequireComponent(typeof(PlayerItemView))]
    public class PlayerItemController : MonoBehaviour, IPointerClickHandler, IPointerDownHandler
    {
        private const float InviteCooldownSeconds = 15f;

        [SerializeField] private PlayerItemView view;
        [SerializeField] private MenuPanelEvent profilePanelEvent;
        [SerializeField] private MenuPanelEvent friendPanelEvent;
        [SerializeField] private MenuPanelEvent menuPanelEvent;

        private Coroutine _inviteCooldownRoutine;
        private ItemAvatarLoader _avatarLoader;

        public PlayerItemView View => view;

        public event Action<PlayerItemView> OnAvatarClicked;
        public event Action<PlayerItemView> OnJoinLobbyClicked;
        public event Action<PlayerItemView> OnInviteClicked;

        public void OnPointerClick(PointerEventData eventData)
        {
        }

        public void OnPointerDown(PointerEventData eventData)
        {
        }

        private void Awake()
        {
            if (view == null) view = GetComponent<PlayerItemView>();
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<PlayerItemView>();
            if (view == null) return;
            
            if (view.Btn_Avatar != null) view.Btn_Avatar.onClick.AddListener(HandleAvatarClick);
            if (view.Btn_JoinLobby != null) view.Btn_JoinLobby.onClick.AddListener(HandleJoinLobbyClick);
            if (view.Btn_Invite != null) view.Btn_Invite.onClick.AddListener(HandleInviteClick);
            if (view.Btn_AddFriend != null) view.Btn_AddFriend.onClick.AddListener(HandleAddFriendClick);
            if (view.Btn_CancelRequest != null) view.Btn_CancelRequest.onClick.AddListener(HandleCancelRequestClick);
            // Có người vào/rời lobby: cập nhật nút Invite (ẩn với người đã ở cùng phòng).
            if (LobbyNetworkManager.Instance != null) LobbyNetworkManager.Instance.OnPlayerListChanged += HandleLobbyPlayersChanged;
            if (view.Data != null) view.RefreshContext();
            if (view.Data != null)
            {
                _avatarLoader ??= new ItemAvatarLoader(view.Btn_Avatar != null ? view.Btn_Avatar.image : null);
                _avatarLoader.Load(view.Data.AvatarUrl, view.Data.UserId);
            }
        }

        private void OnDisable()
        {
            if (_inviteCooldownRoutine != null)
            {
                StopCoroutine(_inviteCooldownRoutine);
                _inviteCooldownRoutine = null;
                SetInviteButtonCooldown(false);
            }

            _avatarLoader?.Cancel();
            if (LobbyNetworkManager.Instance != null) LobbyNetworkManager.Instance.OnPlayerListChanged -= HandleLobbyPlayersChanged;
            if (view == null) return;

            if (view.Btn_Avatar != null) view.Btn_Avatar.onClick.RemoveListener(HandleAvatarClick);
            if (view.Btn_JoinLobby != null) view.Btn_JoinLobby.onClick.RemoveListener(HandleJoinLobbyClick);
            if (view.Btn_Invite != null) view.Btn_Invite.onClick.RemoveListener(HandleInviteClick);
            if (view.Btn_AddFriend != null) view.Btn_AddFriend.onClick.RemoveListener(HandleAddFriendClick);
            if (view.Btn_CancelRequest != null) view.Btn_CancelRequest.onClick.RemoveListener(HandleCancelRequestClick);
        }

        private void HandleLobbyPlayersChanged(System.Collections.Generic.List<PlayerLobbyState> players)
        {
            if (view != null && view.Data != null) view.RefreshContext();
        }

        public void Setup(PlayerSearchResultDto data, PlayerItemMode mode)
        {
            if (view == null) view = GetComponent<PlayerItemView>();
            if (view != null) view.Bind(data, mode);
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

        private async void HandleJoinLobbyClick()
        {
            if (view == null || view.Data == null) return;
            string roomId = view.Data.CurrentRoomId;
            if (string.IsNullOrEmpty(roomId))
            {
                Debug.LogWarning($"[PlayerItemController] Người chơi {view.Data.FullName} không có mã phòng hợp lệ.");
                return;
            }

            SetButtonDimmed(view.Btn_JoinLobby, true);
            await JoinRequestFlow.RequestAsync(roomId, (success, err) =>
            {
                if (view != null) SetButtonDimmed(view.Btn_JoinLobby, false);
                if (success)
                    OnJoinLobbyClicked?.Invoke(view);
                else if (!string.IsNullOrEmpty(err))
                    DongChiMin.Shared.ToastData.Error(err);
            });
        }

        private async void HandleAddFriendClick()
        {
            if (view == null || view.Data == null) return;
            var target = view;
            if (target.Btn_AddFriend != null) target.Btn_AddFriend.interactable = false;
            var result = await FriendRequestData.Instance.SendAsync(target.Data.UserId);
            if (target == null) return;
            if (target.Btn_AddFriend != null) target.Btn_AddFriend.interactable = true;
            if (result == FriendSendResult.Sent)
            {
                target.SetRequestSent(true);
                DongChiMin.Shared.ToastData.Success("Friend request sent");
            }
            else if (result == FriendSendResult.BecameFriends)
                DongChiMin.Shared.ToastData.Success($"You and {target.Data.FullName} are now friends!"); // danh sách tự làm mới
            else DongChiMin.Shared.ToastData.Error("Could not send friend request");
        }

        private async void HandleCancelRequestClick()
        {
            if (view == null || view.Data == null) return;
            var target = view;
            if (target.Btn_CancelRequest != null) target.Btn_CancelRequest.interactable = false;
            bool success = await FriendRequestData.Instance.CancelAsync(target.Data.UserId);
            if (target == null) return;
            if (target.Btn_CancelRequest != null) target.Btn_CancelRequest.interactable = true;
            if (success)
            {
                target.SetRequestSent(false);
                DongChiMin.Shared.ToastData.Show("Friend request cancelled");
            }
            else DongChiMin.Shared.ToastData.Error("Could not cancel friend request");
        }

        private async void HandleInviteClick()
        {
            if (view == null || view.Data == null) return;
            if (_inviteCooldownRoutine != null) return;

            StartInviteCooldown();
            Debug.Log($"Invite requested for {view.Data.FullName} ({view.Data.UserId})");
            string targetName = view.Data.FullName;
            bool success = await LobbyInviteData.Instance.SendAsync(view.Data.UserId);
            if (success) DongChiMin.Shared.ToastData.Success($"Invite sent to {targetName}");
            else if (_inviteCooldownRoutine != null)
            {
                // Gửi lỗi (lý do đã toast): bỏ cooldown để thử lại ngay.
                StopCoroutine(_inviteCooldownRoutine);
                _inviteCooldownRoutine = null;
                SetInviteButtonCooldown(false);
            }
            OnInviteClicked?.Invoke(view);
        }

        private void StartInviteCooldown()
        {
            SetInviteButtonCooldown(true);
            _inviteCooldownRoutine = StartCoroutine(ReleaseInviteButtonAfterCooldown());
        }

        private IEnumerator ReleaseInviteButtonAfterCooldown()
        {
            yield return new WaitForSecondsRealtime(InviteCooldownSeconds);
            _inviteCooldownRoutine = null;
            SetInviteButtonCooldown(false);
        }

        private void SetInviteButtonCooldown(bool isCoolingDown)
        {
            if (view != null) SetButtonDimmed(view.Btn_Invite, isCoolingDown);
        }

        // Disable + làm mờ nút (dùng chung cho Invite cooldown và Join đang chờ host).
        private static void SetButtonDimmed(Button button, bool dimmed)
        {
            if (button == null) return;
            if (!button.TryGetComponent(out CanvasGroup group)) group = button.gameObject.AddComponent<CanvasGroup>();
            button.interactable = !dimmed;
            group.alpha = dimmed ? 0.45f : 1f;
        }
    }
}
