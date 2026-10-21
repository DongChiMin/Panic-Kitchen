using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class LobbyInviteUIController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private LobbyInviteView view;
        private LobbyInviteController controller;
        private FriendView friendView;
        private FriendController friendController;

        private void Awake()
        {
            if (view == null) view = GetComponent<LobbyInviteView>();
            controller = GetComponent<LobbyInviteController>();
            if (view != null)
            {
                friendView = view.GetComponentInChildren<FriendView>(true);
                if (friendView != null)
                    friendController = friendView.GetComponent<FriendController>();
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
            if (friendView == null) return;

            if (!friendView.gameObject.activeSelf)
                friendView.gameObject.SetActive(true);

            friendView.Show();
            if (friendController != null)
            {
                friendController.enabled = true;
                friendController.ResetToDefault();
            }
        }

        private void HideFriendPanel(System.Action onComplete)
        {
            if (friendView == null)
            {
                onComplete?.Invoke();
                return;
            }

            void HideView()
            {
                friendView.Hide(() =>
                {
                    friendView.gameObject.SetActive(false);
                    onComplete?.Invoke();
                });
            }

            if (friendController != null && friendController.enabled)
            {
                friendController.CloseCurrentTab(() =>
                {
                    friendController.enabled = false;
                    HideView();
                });
            }
            else
            {
                HideView();
            }
        }
    }
}
