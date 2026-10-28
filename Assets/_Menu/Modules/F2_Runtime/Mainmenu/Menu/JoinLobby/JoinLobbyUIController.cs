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
        private FriendWidgetController friendWidget;

        private void Awake()
        {
            if (view == null) view = GetComponent<JoinLobbyView>();
            controller = GetComponent<JoinLobbyController>();
            if (view != null && view.FriendField != null)
                friendWidget = view.FriendField.GetComponentInChildren<FriendWidgetController>(true);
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
            if (view.FriendField == null) return;
            view.FriendField.SetActive(true);
            friendWidget?.SetMode(FriendWidgetMode.FriendList);
        }

        private void HideFriendField(System.Action onComplete)
        {
            if (view.FriendField == null)
            {
                onComplete?.Invoke();
                return;
            }

            view.FriendField.SetActive(false);
            onComplete?.Invoke();
        }
    }
}
