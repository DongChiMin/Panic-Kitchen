using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class RegisterUIController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private RegisterView view;
        private RegisterController controller;

        private void Awake()
        {
            if (view == null) view = GetComponent<RegisterView>();
            controller = GetComponent<RegisterController>();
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
                Debug.LogError("RegisterUIController has no RegisterView target.", this);
                command.onComplete?.Invoke();
                return;
            }

            if (command.action == MenuPanelAction.Open)
            {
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
