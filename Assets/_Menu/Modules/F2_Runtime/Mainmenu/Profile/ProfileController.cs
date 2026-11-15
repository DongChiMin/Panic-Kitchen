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

                if (view.IMG_PlayerAvt != null)
                {
                    AvatarDefaults.Apply(view.IMG_PlayerAvt);
                }
            }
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
            if (view.BTN_Invite != null)
                view.BTN_Invite.gameObject.SetActive(IsFromLobby && !isOwnProfile);
        }

        public async void LoadProfileAsync()
        {
            bool isOwnProfile = string.IsNullOrEmpty(targetUserId) || targetUserId == UserSession.UserId;
            SetModeUI(isOwnProfile);

            if (view != null && view.IMG_PlayerAvt != null)
            {
                AvatarDefaults.Apply(view.IMG_PlayerAvt);
            }

            _currentProfile = await ProfileClient.GetProfileAsync(targetUserId);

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

                if (!string.IsNullOrEmpty(_currentProfile.AvatarUrl))
                {
                    Texture2D tex = await ProfileClient.DownloadAvatarAsync(_currentProfile.AvatarUrl);
                    if (tex != null && view.IMG_PlayerAvt != null)
                    {
                        view.IMG_PlayerAvt.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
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

                view.SetOnlineStatus(_currentProfile.Status, !isOwnProfile);
                if (!isOwnProfile)
                {
                    view.SetOthers(IsFriend(), IsRequestSent());
                }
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
                bool success = await FriendRequestData.Instance.SendAsync(targetUserId);
                if (_currentProfile == null) return;
                if (success)
                {
                    _currentProfile.Relationship = FriendRelationshipNames.RequestSent;
                    if (view != null) view.SetOthers(false, true);
                    DongChiMin.Shared.ToastData.Success("Friend request sent");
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
