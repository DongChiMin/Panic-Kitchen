using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class FriendUIController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private FriendView view;
        private FriendController friendController;
        private bool isOpen;
        public bool IsOpen => isOpen;
        private bool closing;
        private bool reopenAfterClose;
        private System.Action closeCallbacks;

        private void Awake()
        {
            friendController = GetComponent<FriendController>();
            if (friendController != null) friendController.enabled = false;
            if (view == null) view = GetComponent<FriendView>();
        }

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
            if (view == null)
            {
                Debug.LogError("FriendUIController has no FriendView target.", this);
                command.onComplete?.Invoke();
                return;
            }

            if (command.action == MenuPanelAction.Open)
            {
                if (closing)
                {
                    reopenAfterClose = true;
                    return;
                }
                isOpen = true;
                view.Show();
                if (friendController != null) friendController.enabled = true;
                friendController?.ResetToDefault();
            }
            else
            {
                if (!isOpen)
                {
                    command.onComplete?.Invoke();
                    return;
                }
                closeCallbacks += command.onComplete;
                if (closing) return;
                closing = true;

                void Finish()
                {
                    if (friendController != null) friendController.enabled = false;
                    view.Hide(() =>
                    {
                        isOpen = false;
                        closing = false;
                        var callbacks = closeCallbacks;
                        closeCallbacks = null;
                        callbacks?.Invoke();
                        if (reopenAfterClose)
                        {
                            reopenAfterClose = false;
                            panelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
                        }
                    });
                }

                if (friendController != null) friendController.CloseCurrentTab(Finish);
                else Finish();
            }
        }

    }
}
