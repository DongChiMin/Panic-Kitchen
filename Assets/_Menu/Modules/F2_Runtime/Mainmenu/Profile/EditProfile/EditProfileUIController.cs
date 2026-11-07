using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>Nhận lệnh mở/đóng panel Edit Profile (nằm ở ProfilePanel, luôn active để nghe event).</summary>
    public sealed class EditProfileUIController : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;
        [SerializeField] private EditProfileView view;

        private void OnEnable() => panelEvent?.Register(HandlePanelCommand);
        private void OnDisable() => panelEvent?.Unregister(HandlePanelCommand);

        private void HandlePanelCommand(MenuPanelCommand command)
        {
            if (view == null) { command.onComplete?.Invoke(); return; }

            if (command.action == MenuPanelAction.Open)
            {
                view.gameObject.SetActive(true);
                view.transform.SetAsLastSibling();
                view.Show();
            }
            else
                view.Hide(() =>
                {
                    view.gameObject.SetActive(false);
                    command.onComplete?.Invoke();
                });
        }
    }
}
