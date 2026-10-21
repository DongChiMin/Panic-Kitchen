using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class FriendListUIController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private FriendTabView tabView;

        private void OnEnable()
        {
            if (panelEvent != null)
                panelEvent.Register(HandlePanelCommand);
        }

        private void OnDisable()
        {
            if (panelEvent != null)
                panelEvent.Unregister(HandlePanelCommand);
        }

        private void HandlePanelCommand(MenuPanelCommand command)
        {
            if (tabView == null)
            {
                Debug.LogError("FriendListUIController has no FriendTabView.", this);
                command.onComplete?.Invoke();
                return;
            }

            if (command.action == MenuPanelAction.Open)
            {
                tabView.Show();
                tabView.GetComponentInParent<FriendController>(true)?.RefreshFriendList();
            }
            else
                tabView.Hide(command.onComplete);
        }
    }
}
