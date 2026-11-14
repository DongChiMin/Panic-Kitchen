using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class MainMenuUIController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private MainMenuView view;
        private MainMenuController controller;

        private void Awake()
        {
            if (view == null) view = GetComponent<MainMenuView>();
            controller = GetComponent<MainMenuController>();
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
                Debug.LogError("MainMenuUIController has no MainMenuView target.", this);
                command.onComplete?.Invoke();
                return;
            }

            if (command.action == MenuPanelAction.Open)
            {
                // Menu đang mở sẵn (vd. đóng Profile/Account mở chồng lên menu) thì không chạy lại hiệu ứng mở.
                if (controller != null && controller.enabled)
                {
                    command.onComplete?.Invoke();
                    return;
                }
                view.Show();
                if (controller != null) controller.enabled = true;
            }
            else
            {
                if (controller != null) controller.enabled = false;
                view.Hide(command.onComplete);
            }
        }
    }
}
