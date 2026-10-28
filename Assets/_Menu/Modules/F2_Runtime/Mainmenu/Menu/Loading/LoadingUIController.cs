using UnityEngine;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;
namespace PanicKitchen.Menu.Runtime
{
    public class LoadingUIController: MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private LoadingView view;
        
        private void OnEnable()
        {
            if (panelEvent != null) panelEvent.Register(OnLoading);
        }

        private void OnDisable()
        {
            if (panelEvent != null) panelEvent.Unregister(OnLoading);
        }

        private void OnLoading(MenuPanelCommand command)
        {
            if (view == null) return;
            if (command.action == MenuPanelAction.Open)
            {
                if (!view.gameObject.activeSelf)
                    view.gameObject.SetActive(true);
                view.Show();
            }
            else
            {
                view.Hide(() =>
                {
                    view.gameObject.SetActive(false);
                    command.onComplete?.Invoke();
                });
            }
        }
    }
}
