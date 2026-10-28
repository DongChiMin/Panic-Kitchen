using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class LobbyInviteUIController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private MenuPanelEvent friendPanelEvent;
        [SerializeField] private LobbyInviteView view;
        private LobbyInviteController controller;

        private void Awake()
        {
            if (view == null) view = GetComponent<LobbyInviteView>();
            controller = GetComponent<LobbyInviteController>();
            if (view != null)
            {
                var widget = view.GetComponentInChildren<FriendWidgetView>(true);
                view.UseFriendWidget(widget);
                var widgetController = view.GetComponentInChildren<FriendWidgetController>(true);
                if (widgetController != null) widgetController.enabled = false;
                var widgetUI = view.GetComponentInChildren<FriendWidgetUIController>(true);
                if (widgetUI != null) widgetUI.enabled = false;
                foreach (var dataController in view.GetComponentsInChildren<FriendWidgetItemsController>(true))
                    dataController.enabled = false;
                var friendPanel = view.GetComponentInChildren<FriendPanelView>(true);
                if (friendPanel != null && friendPanel.FriendListButton != null)
                    friendPanel.FriendListButton.transform.parent.gameObject.SetActive(false);
            }
            if (controller != null) controller.enabled = false;
        }

        private void OnEnable()
        {
            if (panelEvent != null) panelEvent.Register(HandlePanelCommand);
        }

        private void OnDisable()
        {
            if (panelEvent != null) panelEvent.Unregister(HandlePanelCommand);
        }

        private void HandlePanelCommand(MenuPanelCommand command)
        {
            if (view == null)
            {
                Debug.LogError("LobbyInviteUIController has no LobbyInviteView target.", this);
                command.onComplete?.Invoke();
                return;
            }

            if (command.action == MenuPanelAction.Open)
            {
                view.Show();
                ShowFriendPanel();
                if (controller != null) controller.enabled = true;
            }
            else
            {
                HideFriendPanel(() =>
                {
                    if (controller != null) controller.enabled = false;
                    view.Hide(command.onComplete);
                });
            }
        }

        private void ShowFriendPanel()
        {
            friendPanelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }

        private void HideFriendPanel(System.Action onComplete)
        {
            if (friendPanelEvent == null)
            {
                onComplete?.Invoke();
                return;
            }
            friendPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: onComplete));
        }
    }
}
