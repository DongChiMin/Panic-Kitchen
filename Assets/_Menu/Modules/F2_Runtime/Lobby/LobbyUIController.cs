using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class LobbyUIController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private LobbyView view;
        [SerializeField] private MenuPanelEvent menuPanelEvent;
        [SerializeField] private MenuPanelEvent joinLobbyPanelEvent;
        [SerializeField] private MenuPanelEvent friendPanelEvent;
        [SerializeField] private MenuPanelEvent levelListPanelEvent;
        [SerializeField] private MenuPanelEvent invitePanelEvent;
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject joinLobbyPanel;
        [SerializeField] private GameObject friendPanel;
        [SerializeField] private GameObject levelListPanel;
        [SerializeField] private GameObject invitePanel;
        private LobbyController lobbyController;

        private void Awake()
        {
            lobbyController = GetComponent<LobbyController>();
            if (lobbyController != null) lobbyController.enabled = false;
            if (view == null) view = GetComponent<LobbyView>();
        }

        private void OnEnable()
        {
            if (panelEvent != null)
                panelEvent.Register(HandlePanelCommand);
            LobbyManager.EnteredLobby += HandleLobbyEntered;
            LobbyManager.ExitedLobby += HandleLobbyExited;
        }

        private void OnDisable()
        {
            if (panelEvent != null)
                panelEvent.Unregister(HandlePanelCommand);
            LobbyManager.EnteredLobby -= HandleLobbyEntered;
            LobbyManager.ExitedLobby -= HandleLobbyExited;
        }

        private void HandleLobbyEntered()
        {
            void OpenLobby()
            {
                panelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open));
            }

            void CloseMenu()
            {
                if (menuPanel != null && menuPanel.activeSelf && menuPanelEvent != null)
                    menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: OpenLobby));
                else
                    OpenLobby();
            }

            void CloseJoin()
            {
                if (joinLobbyPanel != null && joinLobbyPanel.activeSelf && joinLobbyPanelEvent != null)
                    joinLobbyPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseMenu));
                else
                    CloseMenu();
            }

            if (friendPanel != null && friendPanel.GetComponent<FriendUIController>()?.IsOpen == true && friendPanelEvent != null)
                friendPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseJoin));
            else
                CloseJoin();
        }

        private void HandleLobbyExited()
        {
            void OpenMenu()
            {
                menuPanelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open));
            }

            void CloseLobby()
            {
                if (panelEvent != null)
                    panelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: OpenMenu));
                else
                    OpenMenu();
            }

            void CloseInvite()
            {
                if (invitePanel != null && invitePanel.activeSelf && invitePanelEvent != null)
                    invitePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseLobby));
                else
                    CloseLobby();
            }

            if (levelListPanel != null && levelListPanel.activeSelf && levelListPanelEvent != null)
                levelListPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseInvite));
            else
                CloseInvite();
        }

        private void HandlePanelCommand(MenuPanelCommand command)
        {
            if (view == null)
            {
                Debug.LogError("LobbyUIController has no LobbyView target.", this);
                command.onComplete?.Invoke();
                return;
            }

            if (command.action == MenuPanelAction.Open)
            {
                view.Show();
                if (lobbyController != null) lobbyController.enabled = true;
            }
            else
            {
                if (lobbyController != null) lobbyController.enabled = false;
                view.Hide(command.onComplete);
            }
        }
    }
}
