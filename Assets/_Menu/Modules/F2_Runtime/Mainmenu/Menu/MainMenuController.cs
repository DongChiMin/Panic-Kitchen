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
        [SerializeField] private PanelController panelController;

        [Header("Sub Panels")]
        [SerializeField] private GameObject leaderBoardViewObject;
        [SerializeField] private GameObject friendViewObject;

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

            if (leaderBoardViewObject != null) leaderBoardViewObject.SetActive(false);
            if (friendViewObject != null)
            {
                var friendCtrl = friendViewObject.GetComponent<FriendController>();
                if (friendCtrl != null) friendCtrl.Exit();
                else friendViewObject.SetActive(false);
            }

            PopulateProfileData();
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
            if (panelController == null)
                panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);

            if (panelController != null)
            {
                panelController.SetOnMainMenu(MainMenu.JoinLobby);
            }
        }

        private void OnAccountClicked()
        {
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>();
            if (panelController != null) panelController.SetOnMainMenu(MainMenu.Account);
        }

        private void OnProfileClicked()
        {
            var profileCtrl = FindAnyObjectByType<ProfileController>(FindObjectsInactive.Include);
            bool wasAlreadyActive = profileCtrl != null && profileCtrl.gameObject.activeInHierarchy;
            if (profileCtrl != null)
            {
                profileCtrl.targetUserId = null;
            }
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>();
            if (panelController != null) panelController.SetOnMainMenu(MainMenu.Profile);
            if (wasAlreadyActive && profileCtrl != null)
            {
                profileCtrl.LoadProfileAsync();
            }
        }

        private void OnSettingClicked()
        {
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>();
            if (panelController != null) panelController.SetOnMainMenu(MainMenu.Setting);
        }

        private void OnFriendListClicked()
        {
            if (friendViewObject == null) return;

            var friendCtrl = friendViewObject.GetComponent<FriendController>();
            if (friendViewObject.activeSelf)
            {
                if (friendCtrl != null)
                {
                    friendCtrl.Exit();
                }
                else
                {
                    friendViewObject.SetActive(false);
                }
            }
            else
            {
                friendViewObject.SetActive(true);
            }
        }

        private void OnLeaderBoardClicked()
        {
            if (leaderBoardViewObject != null)
                leaderBoardViewObject.SetActive(!leaderBoardViewObject.activeSelf);
        }

        private void OnLogoutClicked()
        {
            UserSession.ClearSession();
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>();
            if (panelController != null) panelController.SetOnMenu(MenuEnum.Auth);
        }

        private void OnExitClicked()
        {
            Debug.Log("Exiting Game...");
            Application.Quit();
        }
    }
}

