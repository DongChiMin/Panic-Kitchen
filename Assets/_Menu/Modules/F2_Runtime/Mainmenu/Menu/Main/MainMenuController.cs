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
        [SerializeField] private MenuPanelEvent lobbyPanelEvent;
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
                if (view.BTN_CreateLobby != null) view.BTN_CreateLobby.onClick.AddListener(OnCreateLobbyClicked);
                if (view.BTN_JoinLobby != null) view.BTN_JoinLobby.onClick.AddListener(OnJoinLobbyClicked);
                if (view.BTN_Account != null) view.BTN_Account.onClick.AddListener(OnAccountClicked);
                if (view.BTN_Setting != null) view.BTN_Setting.onClick.AddListener(OnSettingClicked);
                if (view.BTN_FriendList != null) view.BTN_FriendList.onClick.AddListener(OnFriendListClicked);
                if (view.BTN_Exit != null) view.BTN_Exit.onClick.AddListener(OnExitClicked);
                if (view.BTN_Profile != null) view.BTN_Profile.onClick.AddListener(OnProfileClicked);
                if (view.BTN_Logout != null) view.BTN_Logout.onClick.AddListener(OnLogoutClicked);
                if (view.BTN_LeaderBoard != null) view.BTN_LeaderBoard.onClick.AddListener(OnLeaderBoardClicked);
            }

            PopulateProfileData();
            FriendRequestData.Instance.OnNewRequestCountChanged += HandleNewRequestCountChanged;
            HandleNewRequestCountChanged(FriendRequestData.Instance.NewRequestCount);
            _ = FriendRequestData.Instance.RefreshAsync();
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
                    Texture2D tex = await ProfileClient.DownloadAvatarAsync(UserSession.AvatarUrl);
                    if (tex != null && view.IMG_Avatar != null)
                    {
                        view.IMG_Avatar.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                        view.IMG_Avatar.enabled = true;
                    }
                    else if (view.IMG_Avatar != null)
                    {
                        view.IMG_Avatar.sprite = null;
                        view.IMG_Avatar.enabled = false;
                    }
                }
                else
                {
                    view.IMG_Avatar.sprite = null;
                    view.IMG_Avatar.enabled = false;
                }
            }

        }

        private void OnDisable()
        {
            if (FriendRequestData.Instance != null)
                FriendRequestData.Instance.OnNewRequestCountChanged -= HandleNewRequestCountChanged;
            if (view != null)
            {
                if (view.BTN_CreateLobby != null) view.BTN_CreateLobby.onClick.RemoveListener(OnCreateLobbyClicked);
                if (view.BTN_JoinLobby != null) view.BTN_JoinLobby.onClick.RemoveListener(OnJoinLobbyClicked);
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

            bool isOnlineSuccess = false;
            try
            {
                isOnlineSuccess = await LobbyManager.CreateLobbyAsync(4, (success, error) =>
                {
                    if (!success)
                    {
                        Debug.LogWarning($"[MainMenuController] Tạo phòng online thất bại: {error}. Chuyển sang Offline Host.");
                    }
                });
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[MainMenuController] Lỗi kết nối online lobby: {ex.Message}. Chuyển sang Offline Host.");
            }

            if (!isOnlineSuccess)
            {
                // Fallback offline host so developer can immediately test character selection and lobby
                if (LobbyData.Instance != null)
                {
                    LobbyData.Instance.SetupAsHost("DEV-LOBBY", "session-dev-01", "OFFLINE", 4);
                    LobbyData.Instance.SetSelectedMap("Level 1");
                }
                if (LobbyNetworkManager.Instance != null)
                {
                    LobbyNetworkManager.Instance.StartOfflineHost();
                }
            }

            if (view != null && view.BTN_CreateLobby != null)
                view.BTN_CreateLobby.interactable = true;

            NavigateFromMenu(lobbyPanelEvent);
        }

        private void OnJoinLobbyClicked()
        {
            NavigateFromMenu(joinLobbyPanelEvent);
        }

        private void HandleNewRequestCountChanged(int count)
        {
            if (view != null) view.SetFriendRequestBadge(count > 0);
        }

        private void OnAccountClicked()
        {
            NavigateFromMenu(accountPanelEvent);
        }

        private void OnProfileClicked()
        {
            NavigateFromMenu(profilePanelEvent);
        }

        private void OnSettingClicked()
        {
            NavigateFromMenu(settingPanelEvent);
        }

        private void OnFriendListClicked()
        {
            friendPanelEvent.Raise(new MenuPanelCommand(friendPanel != null && friendPanel.GetComponent<FriendUIController>()?.IsOpen == true
                ? MenuPanelAction.Close : MenuPanelAction.Open));
        }

        private void OnLeaderBoardClicked()
        {
            leaderboardPanelEvent.Raise(new MenuPanelCommand(leaderboardPanel != null && leaderboardPanel.activeSelf
                ? MenuPanelAction.Close : MenuPanelAction.Open));
        }

        private void OnLogoutClicked()
        {
            UserSession.ClearSession();
            NavigateFromMenu(loginPanelEvent);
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

            if (friendPanel != null && friendPanel.GetComponent<FriendUIController>()?.IsOpen == true)
                friendPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseLeaderboard));
            else
                CloseLeaderboard();
        }

        private void OnExitClicked()
        {
            Debug.Log("Exiting Game...");
            Application.Quit();
        }
    }
}

