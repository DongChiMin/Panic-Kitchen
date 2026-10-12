using UnityEngine;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
namespace PanicKitchen.Menu.Runtime
{
    public class AccountController : MonoBehaviour
    {
        [SerializeField] private AccountView view;
        [SerializeField] private GameObject changePasswordViewObject;
        [SerializeField] private GameObject deleteAccountViewObject;
        [SerializeField] private PanelController panelController;

        private void OnEnable()
        {
            if (view != null)
            {
                view.BTN_Logout.onClick.AddListener(OnLogoutClicked);
                view.BTN_Copy.onClick.AddListener(OnCopyUserIdClicked);
                view.BTN_DeleteAccount.onClick.AddListener(OnDeleteAccountClicked);
                view.BTN_Back.onClick.AddListener(OnBackClicked);
            }

            if (deleteAccountViewObject != null)
                deleteAccountViewObject.SetActive(false);
                
            if (changePasswordViewObject != null)
                changePasswordViewObject.SetActive(false);

            LoadAccountInfoAsync();
        }

        private void OnDisable()
        {
            if (view != null)
            {
                view.BTN_Logout.onClick.RemoveListener(OnLogoutClicked);
                view.BTN_Copy.onClick.RemoveListener(OnCopyUserIdClicked);
                view.BTN_DeleteAccount.onClick.RemoveListener(OnDeleteAccountClicked);
                view.BTN_Back.onClick.RemoveListener(OnBackClicked);
            }
        }

        private void OnBackClicked()
        {
            if (panelController == null)
                panelController = FindAnyObjectByType<PanelController>();

            if (panelController != null)
            {
                panelController.SetOnMainMenu(Core.MainMenu.Menu);
            }
        }

        private async void LoadAccountInfoAsync()
        {
            var accountInfo = await AccountClient.GetAccountAsync();
            if (accountInfo != null && view != null)
            {
                view.SetEmail(accountInfo.Email);
                view.SetUserId(accountInfo.Id);
            }
        }

        private void OnCopyUserIdClicked()
        {
            if (view != null && view.TXT_UserID != null)
            {
                GUIUtility.systemCopyBuffer = view.TXT_UserID.text;
                Debug.Log("User ID copied to clipboard!");
            }
        }

        private void OnDeleteAccountClicked()
        {
            if (deleteAccountViewObject != null)
                deleteAccountViewObject.SetActive(true);
        }

        public void OnChangePasswordClicked() // Có thể call từ Editor nếu bạn thêm nút
        {
            if (changePasswordViewObject != null)
                changePasswordViewObject.SetActive(true);
        }

        private void OnLogoutClicked()
        {
            UserSession.ClearSession();
            
            if (panelController == null)
                panelController = FindAnyObjectByType<PanelController>();

            if (panelController != null)
            {
                panelController.SetOnMenu(Core.MenuEnum.Auth);
            }
        }
    }

}
