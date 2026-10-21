using UnityEngine;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;
namespace PanicKitchen.Menu.Runtime
{
    public class ChangePasswordController : MonoBehaviour
    {
        [SerializeField] private ChangePasswordView view;
        [SerializeField] private MenuPanelEvent changePasswordPanelEvent;

        private void OnEnable()
        {
            if (view != null)
            {
                view.BTN_Change.onClick.AddListener(OnAcceptClicked);
                view.BTN_Back.onClick.AddListener(OnBackClicked);
            }
        }

        private void OnDisable()
        {
            if (view != null)
            {
                view.BTN_Change.onClick.RemoveListener(OnAcceptClicked);
                view.BTN_Back.onClick.RemoveListener(OnBackClicked);
            }
        }

        private async void OnAcceptClicked()
        {
            if (view == null) return;
            string oldPass = view.IF_OldPass.text;
            string newPass = view.IF_NewPass.text;
            string confirm = view.IF_Comfirm.text;

            if (newPass != confirm)
            {
                SetNotification("Passwords do not match", Color.red);
                return;
            }

            if (newPass.Length < 6)
            {
                SetNotification("Password must be at least 6 characters", Color.red);
                return;
            }

            bool success = await ProfileClient.ChangePasswordAsync(oldPass, newPass);
            if (success)
            {
                SetNotification("Password changed successfully", Color.green);
                view.ClearFields();
                changePasswordPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close));
            }
            else
            {
                SetNotification("Failed to change password", Color.red);
            }
        }

        private void SetNotification(string msg, Color color)
        {
            if (view != null && view.TXT_Message != null)
            {
                view.TXT_Message.text = msg;
                view.TXT_Message.color = color;
            }
        }

        private void OnBackClicked()
        {
            if (view != null)
                view.ClearFields();

            changePasswordPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close));
        }
    }

}
