using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.UI;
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
        [SerializeField] private MenuPanelEvent loadingPanelEvent;
        [SerializeField] private MenuPanelEvent loadingFullPanelEvent; // bắt đầu level: loading toàn màn hình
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
            LobbyManager.LobbyOperationStarted += HandleLobbyOperationStarted;
            LobbyManager.LobbyOperationFailed += HandleLobbyOperationFailed;
            LobbyManager.GameplayStartRequested += HandleGameplayStartRequested;
            LobbyManager.GameplayStartCancelled += HandleGameplayStartCancelled;
        }

        private void OnDisable()
        {
            if (panelEvent != null)
                panelEvent.Unregister(HandlePanelCommand);
            LobbyManager.EnteredLobby -= HandleLobbyEntered;
            LobbyManager.ExitedLobby -= HandleLobbyExited;
            LobbyManager.LobbyOperationStarted -= HandleLobbyOperationStarted;
            LobbyManager.LobbyOperationFailed -= HandleLobbyOperationFailed;
            LobbyManager.GameplayStartRequested -= HandleGameplayStartRequested;
            LobbyManager.GameplayStartCancelled -= HandleGameplayStartCancelled;
        }

        private void HandleLobbyOperationStarted()
        {
            if (lobbyController != null && lobbyController.enabled)
                lobbyController.enabled = false;
            loadingPanelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }

        private void HandleLobbyOperationFailed()
        {
            loadingPanelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Close));
        }

        private void HandleGameplayStartRequested()
        {
            // Dùng thẳng màn loading xuyên scene (cùng giao diện với lúc load Gameplay) thay vì panel riêng → không nháy 2 màn khác nhau.
            GameplayLoadingScreen.BeginGameplayLoading();
        }

        private void HandleGameplayStartCancelled()
        {
            GameplayLoadingScreen.CancelGameplayLoading();
        }

        private void HandleLobbyEntered()
        {
            void OpenLobby()
            {
                panelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open, onComplete: () =>
                {
                    loadingPanelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Close));
                    GameplayLoadingScreen.FinishMenuLoading();
                }));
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

            void CloseFriend()
            {
                if (friendPanel != null && friendPanel.GetComponent<FriendPanelUIController>()?.IsOpen == true && friendPanelEvent != null)
                    friendPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseJoin));
                else
                    CloseJoin();
            }

            void CloseInvite()
            {
                if (invitePanel != null && invitePanel.activeSelf && invitePanelEvent != null)
                    invitePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseFriend));
                else
                    CloseFriend();
            }

            if (levelListPanel != null && levelListPanel.activeSelf && levelListPanelEvent != null)
                levelListPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseInvite));
            else
                CloseInvite();
        }

        private void HandleLobbyExited()
        {
            void OpenMenu()
            {
                menuPanelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open));
                GameplayLoadingScreen.FinishMenuLoading();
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

            void CloseFriend()
            {
                if (friendPanel != null && friendPanel.GetComponent<FriendPanelUIController>()?.IsOpen == true && friendPanelEvent != null)
                    friendPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseInvite));
                else
                    CloseInvite();
            }

            if (levelListPanel != null && levelListPanel.activeSelf && levelListPanelEvent != null)
                levelListPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseFriend));
            else
                CloseFriend();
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
                command.onComplete?.Invoke();
            }
            else
            {
                if (lobbyController != null) lobbyController.enabled = false;
                view.Hide(command.onComplete);
            }
        }
    }
}
