using UnityEngine;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class DeleteAccountController : MonoBehaviour
    {
        [SerializeField] private DeleteAccountView view;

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

            gameObject.SetActive(false); // Ẩn panel đi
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
                    var panelController = FindAnyObjectByType<PanelController>();
                    if (panelController != null)
                    {
                        panelController.SetOnMenu(Core.MenuEnum.Auth);
                    }
                    gameObject.SetActive(false); // Ẩn panel (thực tế lúc này đã chuyển scene/menu)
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
