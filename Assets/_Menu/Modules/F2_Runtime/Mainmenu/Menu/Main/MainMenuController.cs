using System.Collections.Generic;
using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("View")]
        [SerializeField] private MainMenuView view;
        [SerializeField] private MenuPanelEvent menuPanelEvent;
        [SerializeField] private MenuPanelEvent joinLobbyPanelEvent;
        [SerializeField] private MenuPanelEvent accountPanelEvent;
        [SerializeField] private MenuPanelEvent profilePanelEvent;
        [SerializeField] private MenuPanelEvent settingPanelEvent;
        [SerializeField] private MenuPanelEvent friendPanelEvent;
        [SerializeField] private MenuPanelEvent leaderboardPanelEvent;
        [SerializeField] private MenuPanelEvent loginPanelEvent;
        [SerializeField] private GameObject friendPanel;
        [SerializeField] private GameObject leaderboardPanel;

        private void OnEnable()
        {
            if (view != null)
            {
                if (view.BTN_CreateLobby != null) { view.BTN_CreateLobby.onClick.RemoveListener(OnCreateLobbyClicked); view.BTN_CreateLobby.onClick.AddListener(OnCreateLobbyClicked); }
                if (view.BTN_JoinLobby != null) { view.BTN_JoinLobby.onClick.RemoveListener(OnJoinLobbyClicked); view.BTN_JoinLobby.onClick.AddListener(OnJoinLobbyClicked); }
                if (view.BTN_Tutorial != null) { view.BTN_Tutorial.onClick.RemoveListener(TutorialLauncher.StartFromMenu); view.BTN_Tutorial.onClick.AddListener(TutorialLauncher.StartFromMenu); }
                if (view.BTN_Account != null) { view.BTN_Account.onClick.RemoveListener(OnAccountClicked); view.BTN_Account.onClick.AddListener(OnAccountClicked); }
                if (view.BTN_Setting != null) { view.BTN_Setting.onClick.RemoveListener(OnSettingClicked); view.BTN_Setting.onClick.AddListener(OnSettingClicked); }
                if (view.BTN_FriendList != null) { view.BTN_FriendList.onClick.RemoveListener(OnFriendListClicked); view.BTN_FriendList.onClick.AddListener(OnFriendListClicked); }
                if (view.BTN_Exit != null) { view.BTN_Exit.onClick.RemoveListener(OnExitClicked); view.BTN_Exit.onClick.AddListener(OnExitClicked); }
                if (view.BTN_Profile != null) { view.BTN_Profile.onClick.RemoveListener(OnProfileClicked); view.BTN_Profile.onClick.AddListener(OnProfileClicked); }
                if (view.BTN_Logout != null) { view.BTN_Logout.onClick.RemoveListener(OnLogoutClicked); view.BTN_Logout.onClick.AddListener(OnLogoutClicked); }
                if (view.BTN_LeaderBoard != null) { view.BTN_LeaderBoard.onClick.RemoveListener(OnLeaderBoardClicked); view.BTN_LeaderBoard.onClick.AddListener(OnLeaderBoardClicked); }
            }

            PopulateProfileData();
            UserSession.OnUsernameChanged += HandleUsernameChanged;
            FriendRequestData.Instance.OnNewRequestCountChanged +=HandleNewRequestCountChanged;
            FriendRequestData.Instance.OnNewFriendsChanged += RefreshFriendBadge;
            HandleNewRequestCountChanged(FriendRequestData.Instance.NewRequestCount);
            _ = FriendRequestData.Instance.RefreshAsync();
            _ = FriendRequestData.Instance.SyncNewFriendsAsync(); // bạn mới được chấp nhận lúc mình offline
        }

        private void HandleUsernameChanged(string username)
        {
            if (view != null && view.TXT_PlayerName != null) view.TXT_PlayerName.text = username;
        }

        private async void PopulateProfileData()
        {
            if (view == null) return;

            if (view.TXT_PlayerName != null)
                view.TXT_PlayerName.text = UserSession.Username;

            if (view.TXT_Email != null)
                view.TXT_Email.text = UserSession.Email;

            if (view.IMG_Avatar != null)
            {
                if (!string.IsNullOrEmpty(UserSession.AvatarUrl))
                {
                    AvatarCache.RememberUser(UserSession.UserId, UserSession.AvatarUrl);
                    // Đã có trong cache thì gán ngay (mở lại menu không nháy ảnh mặc định).
                    Sprite avatar = AvatarCache.TryGet(UserSession.AvatarUrl, out Sprite cached)
                        ? cached
                        : await AvatarCache.GetAsync(UserSession.AvatarUrl);
                    if (avatar != null && view.IMG_Avatar != null)
                    {
                        view.IMG_Avatar.sprite = avatar;
                        view.IMG_Avatar.enabled = true;
                    }
                    else if (view.IMG_Avatar != null)
                    {
                        AvatarDefaults.Apply(view.IMG_Avatar);
                    }
                }
                else
                {
                    AvatarDefaults.Apply(view.IMG_Avatar);
                }
            }

        }

        private void OnDisable()
        {
            UserSession.OnUsernameChanged -= HandleUsernameChanged;
            if (FriendRequestData.Instance != null)
            {
                FriendRequestData.Instance.OnNewRequestCountChanged -= HandleNewRequestCountChanged;
                FriendRequestData.Instance.OnNewFriendsChanged -= RefreshFriendBadge;
            }
            if (view != null)
            {
                if (view.BTN_CreateLobby != null) view.BTN_CreateLobby.onClick.RemoveListener(OnCreateLobbyClicked);
                if (view.BTN_JoinLobby != null) view.BTN_JoinLobby.onClick.RemoveListener(OnJoinLobbyClicked);
                if (view.BTN_Tutorial != null) view.BTN_Tutorial.onClick.RemoveListener(TutorialLauncher.StartFromMenu);
                if (view.BTN_Account != null) view.BTN_Account.onClick.RemoveListener(OnAccountClicked);
                if (view.BTN_Setting != null) view.BTN_Setting.onClick.RemoveListener(OnSettingClicked);
                if (view.BTN_FriendList != null) view.BTN_FriendList.onClick.RemoveListener(OnFriendListClicked);
                if (view.BTN_Exit != null) view.BTN_Exit.onClick.RemoveListener(OnExitClicked);
                if (view.BTN_Profile != null) view.BTN_Profile.onClick.RemoveListener(OnProfileClicked);
                if (view.BTN_Logout != null) view.BTN_Logout.onClick.RemoveListener(OnLogoutClicked);
                if (view.BTN_LeaderBoard != null) view.BTN_LeaderBoard.onClick.RemoveListener(OnLeaderBoardClicked);
            }
        }

        private async void OnCreateLobbyClicked()
        {
            if (view != null && view.BTN_CreateLobby != null)
                view.BTN_CreateLobby.interactable = false;

            await LobbyManager.CreateLobbyAsync(4, (success, error) =>
            {
                if (view != null && view.BTN_CreateLobby != null)
                    view.BTN_CreateLobby.interactable = true;

                if (!success)
                {
                    Debug.LogError($"[MainMenuController] Tạo phòng thất bại: {error}");
                }
            });
        }

        private void OnJoinLobbyClicked()
        {
            NavigateFromMenu(joinLobbyPanelEvent);
        }

        private void HandleNewRequestCountChanged(int count)
        {
            RefreshFriendBadge();
        }

        // Chấm đỏ nút Friend: có lời mời kết bạn mới hoặc có người vừa đồng ý kết bạn.
        private void RefreshFriendBadge()
        {
            var data = FriendRequestData.Instance;
            if (view != null) view.SetFriendRequestBadge(data != null && (data.NewRequestCount > 0 || data.HasNewFriends));
        }

        private void OnAccountClicked()
        {
            // Account mở chồng lên menu chính (menu vẫn hiện phía sau), không đóng menu như các trang khác.
            accountPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }

        private void OnProfileClicked()
        {
            // Profile (và Account mở từ Profile) chồng lên menu chính: menu vẫn hiện phía sau thay vì bị ẩn.
            profilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }

        private void OnSettingClicked()
        {
            NavigateFromMenu(settingPanelEvent);
        }

        private void OnFriendListClicked()
        {
            friendPanelEvent.Raise(new MenuPanelCommand(friendPanel != null && friendPanel.GetComponent<FriendPanelUIController>()?.IsOpen == true
                ? MenuPanelAction.Close : MenuPanelAction.Open));
        }

        private void OnLeaderBoardClicked()
        {
            leaderboardPanelEvent.Raise(new MenuPanelCommand(leaderboardPanel != null && leaderboardPanel.activeSelf
                ? MenuPanelAction.Close : MenuPanelAction.Open));
        }

        private void OnLogoutClicked()
        {
            DongChiMin.Shared.ConfirmData.Ask("LOG OUT", "Are you sure you want to log out?", () =>
            {
                UserSession.ClearSession();
                NavigateFromMenu(loginPanelEvent);
            }, "LOG OUT");
        }

        private void NavigateFromMenu(MenuPanelEvent destination)
        {
            void CloseMenu() => menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close,
                onComplete: () => destination.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
            void CloseLeaderboard()
            {
                if (leaderboardPanel != null && leaderboardPanel.activeSelf)
                    leaderboardPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseMenu));
                else
                    CloseMenu();
            }

            if (friendPanel != null && friendPanel.GetComponent<FriendPanelUIController>()?.IsOpen == true)
                friendPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseLeaderboard));
            else
                CloseLeaderboard();
        }

        private void OnExitClicked()
        {
            DongChiMin.Shared.ConfirmData.Ask("QUIT GAME", "Are you sure you want to quit the game?", QuitGame, "QUIT");
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
