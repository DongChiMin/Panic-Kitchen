using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class LoginPanelUIController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private LoginView loginView;
        private LoginController loginController;

        private void Awake()
        {
            loginController = GetComponent<LoginController>();
            if (loginController != null) loginController.enabled = false;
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
            if (loginView == null)
            {
                Debug.LogError("LoginPanelUIController has no LoginView target.", this);
                command.onComplete?.Invoke();
                return;
            }

            if (command.action == MenuPanelAction.Open)
            {
                loginView.Show();
                if (loginController != null) loginController.enabled = true;
            }
            else
            {
                if (loginController != null) loginController.enabled = false;
                loginView.Hide(command.onComplete);
            }
        }
    }
}
