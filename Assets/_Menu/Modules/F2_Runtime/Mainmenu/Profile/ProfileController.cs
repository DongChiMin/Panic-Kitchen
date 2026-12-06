using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
namespace PanicKitchen.Menu.Runtime
{
    public class ProfileController : MonoBehaviour
    {
        [SerializeField] private ProfileView view;
        [SerializeField] private MenuPanelEvent profilePanelEvent;
        [SerializeField] private MenuPanelEvent menuPanelEvent;
        [SerializeField] private MenuPanelEvent accountPanelEvent;
        [SerializeField] private MenuPanelEvent editProfilePanelEvent;

        public bool IsFromLobby { get; set; }

        private ProfileResponseDto _currentProfile;

        public string targetUserId = null; // Set this before enabling if viewing someone else's profile

        /// <summary>Dữ liệu profile đang hiển thị (EditProfileController đọc để điền sẵn form).</summary>
        public ProfileResponseDto CurrentProfile => _currentProfile;
        public Sprite CurrentAvatar => view != null && view.IMG_PlayerAvt != null ? view.IMG_PlayerAvt.sprite : null;

        private void OnEnable()
        {
            if (view != null)
            {
                view.BTN_Edit.onClick.AddListener(OnEditClicked);
                if (view.BTN_Account != null)
                    view.BTN_Account.onClick.AddListener(OnAccountClicked);
                if (view.BTN_Back != null) view.BTN_Back.onClick.AddListener(OnBackClicked);
                if (view.BTN_Action != null) view.BTN_Action.onClick.AddListener(OnActionClicked);
                if (view.BTN_Invite != null)
                    view.BTN_Invite.onClick.AddListener(OnInviteClicked);
            }
            // Người đang xem vào/rời lobby khi panel đang mở => cập nhật nút Invite.
            if (LobbyNetworkManager.Instance != null) LobbyNetworkManager.Instance.OnPlayerListChanged += HandleLobbyPlayersChanged;
            LoadProfileAsync();
        }

        private void OnDisable()
        {
            if (view != null)
            {
                view.BTN_Edit.onClick.RemoveListener(OnEditClicked);
                if (view.BTN_Account != null) view.BTN_Account.onClick.RemoveListener(OnAccountClicked);
                if (view.BTN_Back != null) view.BTN_Back.onClick.RemoveListener(OnBackClicked);
                if (view.BTN_Action != null) view.BTN_Action.onClick.RemoveListener(OnActionClicked);
                if (view.BTN_Invite != null) view.BTN_Invite.onClick.RemoveListener(OnInviteClicked);
                // Không đặt lại ảnh mặc định ở đây: panel đang chạy hiệu ứng đóng sẽ nháy placeholder.
            }
            if (LobbyNetworkManager.Instance != null) LobbyNetworkManager.Instance.OnPlayerListChanged -= HandleLobbyPlayersChanged;
            targetUserId = null; // Reset when closed
        }

        private void OnBackClicked()
        {
            if (IsFromLobby)
                profilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close));
            else
                profilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close,
                    onComplete: () => menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }

        private void OnAccountClicked()
        {
            // Account mở chồng lên Profile, không đóng Profile.
            if (!IsFromLobby)
                accountPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }

        private void OnEditClicked()
        {
            // Edit Profile là panel riêng mở chồng lên Profile.
            if (_currentProfile != null) editProfilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }

        private void SetModeUI(bool isOwnProfile)
        {
            if (view == null) return;

            view.USER_ModeButton.SetActive(isOwnProfile);
            view.OTHER_ModeButton.SetActive(!isOwnProfile);
            if (view.BTN_Account != null)
                view.BTN_Account.gameObject.SetActive(!IsFromLobby);
            UpdateInviteButton(isOwnProfile);
        }

        // Invite chỉ hiện khi mở từ lobby, xem người khác, người đó chưa ở trong phòng và không offline/đang chơi.
        private void UpdateInviteButton(bool isOwnProfile)
        {
            if (view == null || view.BTN_Invite == null) return;
            bool show = IsFromLobby && !isOwnProfile && !LobbyNetworkManager.IsMember(targetUserId);
            if (show && _currentProfile != null &&
                System.Enum.TryParse(_currentProfile.Status, true, out OnlineStatus status))
                show = status == OnlineStatus.Online || status == OnlineStatus.InLobby;
            view.BTN_Invite.gameObject.SetActive(show);
        }

        private void HandleLobbyPlayersChanged(System.Collections.Generic.List<PlayerLobbyState> players)
        {
            UpdateInviteButton(string.IsNullOrEmpty(targetUserId) || targetUserId == UserSession.UserId);
        }

        public async void LoadProfileAsync()
        {
            bool isOwnProfile = string.IsNullOrEmpty(targetUserId) || targetUserId == UserSession.UserId;
            _currentProfile = null; // tránh dùng trạng thái online của người xem trước đó
            SetModeUI(isOwnProfile);

            // Đã từng thấy avatar người này (danh sách bạn, lobby, lần mở trước) => hiện ngay, khỏi nháy ảnh mặc định.
            string avatarUserId = isOwnProfile ? UserSession.UserId : targetUserId;
            if (isOwnProfile) AvatarCache.RememberUser(UserSession.UserId, UserSession.AvatarUrl);
            if (view != null && view.IMG_PlayerAvt != null)
            {
                if (AvatarCache.TryGetForUser(avatarUserId, out Sprite knownAvatar))
                {
                    view.IMG_PlayerAvt.sprite = knownAvatar;
                    view.IMG_PlayerAvt.enabled = true;
                }
                else AvatarDefaults.Apply(view.IMG_PlayerAvt);
            }

            string requestedUserId = targetUserId;
            _currentProfile = await ProfileClient.GetProfileAsync(targetUserId);
            if (this == null || requestedUserId != targetUserId) return; // đã đóng/chuyển sang người khác trong lúc tải

            if (_currentProfile == null)
            {
                Debug.LogError("Profile is null after fetching!");
                return;
            }

            if (!string.IsNullOrEmpty(targetUserId) && _currentProfile.Relationship != "Self")
                FriendRequestData.Instance.SyncSentState(targetUserId, _currentProfile.Relationship);

            Debug.Log($"Loaded profile: {_currentProfile.FullName}, MaxStage: {_currentProfile.MaxStage}");

            if (view != null)
            {
                if (view.TXT_PlayerName != null) view.TXT_PlayerName.text = _currentProfile.FullName;
                view.SetDescription(_currentProfile.Description);

                // Nhãn (MAX STAGE / PLAYED / STARS) nằm sẵn trên prefab, ở đây chỉ ghi số.
                if (view.TXT_MaxLv != null) view.TXT_MaxLv.text = _currentProfile.MaxStage.ToString();
                if (view.TXT_TotalPlayed != null) view.TXT_TotalPlayed.text = _currentProfile.TotalPlayed.ToString();
                if (view.TXT_TotalStar != null) view.TXT_TotalStar.text = _currentProfile.TotalStars.ToString();

                AvatarCache.RememberUser(avatarUserId, _currentProfile.AvatarUrl);
                if (!string.IsNullOrEmpty(_currentProfile.AvatarUrl))
                {
                    Sprite avatar = await AvatarCache.GetAsync(_currentProfile.AvatarUrl);
                    if (this == null || requestedUserId != targetUserId) return;
                    if (avatar != null && view.IMG_PlayerAvt != null)
                    {
                        view.IMG_PlayerAvt.sprite = avatar;
                        view.IMG_PlayerAvt.enabled = true;
                    }
                    else if (view.IMG_PlayerAvt != null)
                    {
                        AvatarDefaults.Apply(view.IMG_PlayerAvt);
                    }
                }
                else if (view.IMG_PlayerAvt != null)
                {
                    AvatarDefaults.Apply(view.IMG_PlayerAvt);
                }

                // Chỉ bạn bè mới thấy trạng thái online/offline của nhau.
                view.SetOnlineStatus(_currentProfile.Status, !isOwnProfile && _currentProfile.Relationship == FriendRelationshipNames.Friend);
                if (!isOwnProfile)
                {
                    view.SetOthers(IsFriend(), IsRequestSent());
                }
                UpdateInviteButton(isOwnProfile); // đã biết trạng thái online của người này
            }
        }

        private async void OnActionClicked()
        {
            if (string.IsNullOrEmpty(targetUserId) || _currentProfile == null) return;

            if (IsFriend())
            {
                Debug.Log($"[ProfileController] Unfriending user {targetUserId}...");
                bool success = await FriendRequestData.Instance.RemoveFriendAsync(targetUserId);
                if (success)
                {
                    _currentProfile.Relationship = "Stranger";
                    if (view != null) view.SetOthers(false);
                    Debug.Log("[ProfileController] Unfriended successfully.");
                    DongChiMin.Shared.ToastData.Show("Friend removed");
                }
                else DongChiMin.Shared.ToastData.Error("Could not remove friend");
            }
            else if (IsRequestSent())
            {
                bool cancelled = await FriendRequestData.Instance.CancelAsync(targetUserId);
                if (_currentProfile == null) return;
                if (cancelled)
                {
                    _currentProfile.Relationship = FriendRelationshipNames.Stranger;
                    if (view != null) view.SetOthers(false);
                    DongChiMin.Shared.ToastData.Show("Friend request cancelled");
                }
                else DongChiMin.Shared.ToastData.Error("Could not cancel friend request");
            }
            else
            {
                Debug.Log($"[ProfileController] Sending friend request to user {targetUserId}...");
                var result = await FriendRequestData.Instance.SendAsync(targetUserId);
                if (_currentProfile == null) return;
                if (result == FriendSendResult.Sent)
                {
                    _currentProfile.Relationship = FriendRelationshipNames.RequestSent;
                    if (view != null) view.SetOthers(false, true);
                    DongChiMin.Shared.ToastData.Success("Friend request sent");
                }
                else if (result == FriendSendResult.BecameFriends)
                {
                    _currentProfile.Relationship = FriendRelationshipNames.Friend;
                    if (view != null) view.SetOthers(true);
                    DongChiMin.Shared.ToastData.Success("You are now friends!");
                }
                else DongChiMin.Shared.ToastData.Error("Could not send friend request");
            }
        }

        private bool IsFriend() =>
            _currentProfile != null && _currentProfile.Relationship == FriendRelationshipNames.Friend;

        private bool IsRequestSent() =>
            _currentProfile != null && _currentProfile.Relationship != FriendRelationshipNames.Friend &&
            (_currentProfile.Relationship == FriendRelationshipNames.RequestSent ||
             FriendRequestData.Instance != null && FriendRequestData.Instance.IsRequestSent(targetUserId));

        private async void OnInviteClicked()
        {
            if (string.IsNullOrEmpty(targetUserId)) return;

            Debug.Log($"[ProfileController] Sending lobby invite to {targetUserId}...");
            bool success = await LobbyInviteData.Instance.SendAsync(targetUserId);
            if (success)
            {
                Debug.Log($"[ProfileController] Lobby invite sent successfully to {targetUserId}.");
            }
        }
    }
}
