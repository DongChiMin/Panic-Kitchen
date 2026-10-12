using UnityEngine;
using PanicKitchen.Menu.Core;

namespace PanicKitchen.Menu.Runtime
{
    public class PanelController : MonoBehaviour
    {
        [Header("Canvas Menu")]
        [SerializeField] private GameObject authMenu;
        [SerializeField] private GameObject mainMenu;
        [SerializeField] private GameObject lobbyMenu;

        [Header("Auth Menu")]
        [SerializeField] private GameObject loginPanel;
        [SerializeField] private GameObject registerPanel;

        [Header("MainMenu Panel")]
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject accountPanel;
        [SerializeField] private GameObject profilePanel;
        [SerializeField] private GameObject joinLobbyPanel;
        [SerializeField] private GameObject settingPanel;

        [Header("Lobby Panel")]
        [SerializeField] private GameObject lobbyPanel;
        [SerializeField] private GameObject lvListPanel;
        [SerializeField] private GameObject invitePanel;
        [SerializeField] private GameObject profileLPanel;

        [Header("UI")]
        [SerializeField] private GameObject MenuUIO;

        public bool IsInLobby => lobbyMenu != null && lobbyMenu.activeSelf;
        public bool IsInMainMenu => mainMenu != null && mainMenu.activeSelf;
        public Transform LobbyMenuTransform => lobbyMenu != null ? lobbyMenu.transform : null;
        public GameObject ProfileLPanel => profileLPanel;
        public GameObject ProfilePanel => profilePanel;

        public void SetOnMenu(MenuEnum menuType)
        {
            if (authMenu == null || mainMenu == null || lobbyMenu == null) return;
            authMenu.SetActive(false);
            mainMenu.SetActive(false);
            lobbyMenu.SetActive(false);

            switch (menuType)
            {
                case MenuEnum.Auth:
                    authMenu.SetActive(true);
                    ResetAuthMenu();
                    break;

                case MenuEnum.Main:
                    mainMenu.SetActive(true);
                    ResetMainMenu();
                    break;

                case MenuEnum.Lobby:
                    lobbyMenu.SetActive(true);
                    ResetLobbyMenu();
                    break;
            }
        }

        public void SetOnAuthMenu(AuthMenu type)
        {
            if (authMenu == null || !authMenu.activeSelf) return;
            if (loginPanel != null) loginPanel.SetActive(type == AuthMenu.Login);
            if (registerPanel != null) registerPanel.SetActive(type == AuthMenu.Register);
        }

        public void SetOnMainMenu(MainMenu type)
        {
            if (mainMenu == null || !mainMenu.activeSelf) return;
            if (menuPanel != null) menuPanel.SetActive(type == MainMenu.Menu);
            if (profilePanel != null) profilePanel.SetActive(type == MainMenu.Profile);
            if (accountPanel != null) accountPanel.SetActive(type == MainMenu.Account);
            if (joinLobbyPanel != null) joinLobbyPanel.SetActive(type == MainMenu.JoinLobby);
            if (settingPanel != null) settingPanel.SetActive(type == MainMenu.Setting);
        }

        public void SetOnLobbyMenu(LobbyMenu type)
        {
            if (lobbyMenu == null || !lobbyMenu.activeSelf) return;
            if (lobbyPanel != null) lobbyPanel.SetActive(type == LobbyMenu.Lobby);
            if (lvListPanel != null) lvListPanel.SetActive(type == LobbyMenu.LevelList);
            if (profileLPanel != null) profileLPanel.SetActive(type == LobbyMenu.Profile);
            if (invitePanel != null) invitePanel.SetActive(type == LobbyMenu.Invite);
        }

        private void ResetAuthMenu()
        {
            if (MenuUIO != null) MenuUIO.SetActive(true);
            SetOnAuthMenu(AuthMenu.Login);
        }

        private void ResetMainMenu()
        {
            if (MenuUIO != null) MenuUIO.SetActive(true);
            SetOnMainMenu(MainMenu.Menu);
        }

        private void ResetLobbyMenu()
        {
            MenuUIO?.SetActive(false);
            SetOnLobbyMenu(LobbyMenu.Lobby);
        }
    }
}
