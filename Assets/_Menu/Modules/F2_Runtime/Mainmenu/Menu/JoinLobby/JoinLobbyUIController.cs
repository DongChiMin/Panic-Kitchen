using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class JoinLobbyUIController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private JoinLobbyView view;
        private JoinLobbyController controller;
        private FriendView friendView;
        private FriendController friendController;

        private void Awake()
        {
            if (view == null) view = GetComponent<JoinLobbyView>();
            controller = GetComponent<JoinLobbyController>();
            if (view != null && view.FriendField != null)
            {
                friendView = view.FriendField.GetComponentInChildren<FriendView>(true);
                if (friendView != null) friendController = friendView.GetComponent<FriendController>();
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
                Debug.LogError("JoinLobbyUIController has no JoinLobbyView target.", this);
                command.onComplete?.Invoke();
                return;
            }

            if (command.action == MenuPanelAction.Open)
            {
                view.Show();
                ShowFriendField();
                if (controller != null) controller.enabled = true;
            }
            else
            {
                if (controller != null) controller.enabled = false;
                HideFriendField(() => view.Hide(command.onComplete));
            }
        }

        private void ShowFriendField()
        {
            if (view.FriendField == null || friendView == null) return;
            view.FriendField.SetActive(true);
            friendView.gameObject.SetActive(true);
            friendView.Show();
            if (friendController != null)
            {
                friendController.enabled = true;
                friendController.ResetToDefault();
            }
        }

        private void HideFriendField(System.Action onComplete)
        {
            if (view.FriendField == null || friendView == null)
            {
                onComplete?.Invoke();
                return;
            }

            void HideView()
            {
                friendView.Hide(() =>
                {
                    view.FriendField.SetActive(false);
                    onComplete?.Invoke();
                });
            }

            if (friendController != null && friendController.enabled)
                friendController.CloseCurrentTab(() =>
                {
                    friendController.enabled = false;
                    HideView();
                });
            else
                HideView();
        }
    }
}
