using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class LevelListUIController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private LevelListView view;
        private LevelListController controller;

        private void Awake()
        {
            if (view == null) view = GetComponent<LevelListView>();
            controller = GetComponent<LevelListController>();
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
                Debug.LogError("LevelListUIController has no LevelListView target.", this);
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
