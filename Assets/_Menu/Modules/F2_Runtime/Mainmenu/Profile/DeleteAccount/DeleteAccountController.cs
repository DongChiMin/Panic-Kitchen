using UnityEngine;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;

namespace PanicKitchen.Menu.Runtime
{
    public class DeleteAccountController : MonoBehaviour
    {
        [SerializeField] private DeleteAccountView view;
        [SerializeField] private MenuPanelEvent deleteAccountPanelEvent;
        [SerializeField] private MenuPanelEvent accountPanelEvent;
        [SerializeField] private MenuPanelEvent loginPanelEvent;
        [SerializeField] private MenuPanelEvent profilePanelEvent;

        private void OnEnable()
        {
            if (view != null)
            {
                view.BTN_Comfirm.onClick.AddListener(OnConfirmDeleteClicked);
                view.BTN_Back.onClick.AddListener(OnCancelDeleteClicked);
            }
        }

        private void OnDisable()
        {
            if (view != null)
            {
                view.BTN_Comfirm.onClick.RemoveListener(OnConfirmDeleteClicked);
                view.BTN_Back.onClick.RemoveListener(OnCancelDeleteClicked);
            }
        }

        private void OnCancelDeleteClicked()
        {
            if (view != null)
                view.ClearFields();

            deleteAccountPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close));
        }

        private async void OnConfirmDeleteClicked()
        {
            if (view != null && view.IF_ComfirmText.text == "DeleteAccount")
            {
                bool success = await AccountClient.DeleteAccountAsync();
                if (success)
                {
                    Debug.Log("Account deleted successfully!");
                    UserSession.ClearSession();
                    deleteAccountPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () =>
                        accountPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () =>
                        {
                            if (profilePanelEvent != null)
                                profilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () =>
                                    loginPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
                            else loginPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
                        }))));
                }
                else
                {
                    Debug.LogError("Failed to delete account");
                }
            }
            else
            {
                // Nhập sai text -> Clear
                if (view != null)
                    view.ClearFields();
            }
        }
    }
}
