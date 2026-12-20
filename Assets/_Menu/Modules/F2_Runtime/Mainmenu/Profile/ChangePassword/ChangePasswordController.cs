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

            if (string.IsNullOrEmpty(oldPass))
            {
                DongChiMin.Shared.ToastData.Error("Please enter your current password.");
                return;
            }

            if (newPass.Length < AuthFeedback.MinPasswordLength)
            {
                DongChiMin.Shared.ToastData.Error($"Your new password must be at least {AuthFeedback.MinPasswordLength} characters.");
                return;
            }

            if (newPass == oldPass)
            {
                DongChiMin.Shared.ToastData.Error("Your new password must be different from the current one.");
                return;
            }

            if (newPass != confirm)
            {
                DongChiMin.Shared.ToastData.Error("The new passwords don't match. Please check and try again.");
                return;
            }

            bool success = await ProfileClient.ChangePasswordAsync(oldPass, newPass);
            if (this == null) return;
            if (success)
            {
                DongChiMin.Shared.ToastData.Success("Password changed successfully");
                view.ClearFields();
                changePasswordPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close));
            }
            else
            {
                DongChiMin.Shared.ToastData.Error("Couldn't change your password. Check that your current password is correct.");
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
