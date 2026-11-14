using UnityEngine;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;
namespace PanicKitchen.Menu.Runtime
{
    public class AccountController : MonoBehaviour
    {
        [SerializeField] private AccountView view;
        [SerializeField] private MenuPanelEvent accountPanelEvent;
        [SerializeField] private MenuPanelEvent menuPanelEvent;
        [SerializeField] private MenuPanelEvent deleteAccountPanelEvent;
        [SerializeField] private MenuPanelEvent changePasswordPanelEvent;
        [SerializeField] private MenuPanelEvent loginPanelEvent;
        [SerializeField] private MenuPanelEvent profilePanelEvent;
        private DeleteAccountView deleteAccountView;
        private ChangePasswordView changePasswordView;

        private void Awake()
        {
            if (view == null) view = GetComponent<AccountView>();
            deleteAccountView = GetComponentInChildren<DeleteAccountView>(true);
            changePasswordView = GetComponentInChildren<ChangePasswordView>(true);
        }

        private void OnEnable()
        {
            view?.SetChangePasswordAvailable(false);
            if (view != null)
            {
                view.BTN_Logout.onClick.AddListener(OnLogoutClicked);
                view.BTN_Copy.onClick.AddListener(OnCopyUserIdClicked);
                view.BTN_DeleteAccount.onClick.AddListener(OnDeleteAccountClicked);
                if (view.BTN_ChangePassword != null)
                    view.BTN_ChangePassword.onClick.AddListener(OnChangePasswordClicked);
                view.BTN_Back.onClick.AddListener(OnBackClicked);
            }

            LoadAccountInfoAsync();
        }

        private void OnDisable()
        {
            if (deleteAccountView != null) deleteAccountView.gameObject.SetActive(false);
            if (changePasswordView != null) changePasswordView.gameObject.SetActive(false);
            if (view != null)
            {
                view.BTN_Logout.onClick.RemoveListener(OnLogoutClicked);
                view.BTN_Copy.onClick.RemoveListener(OnCopyUserIdClicked);
                view.BTN_DeleteAccount.onClick.RemoveListener(OnDeleteAccountClicked);
                if (view.BTN_ChangePassword != null)
                    view.BTN_ChangePassword.onClick.RemoveListener(OnChangePasswordClicked);
                view.BTN_Back.onClick.RemoveListener(OnBackClicked);
            }
        }

        private void OnBackClicked()
        {
            // Quay lại Profile (vẫn đang mở phía dưới).
            accountPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close));
        }

        private async void LoadAccountInfoAsync()
        {
            var accountInfo = await AccountClient.GetAccountAsync();
            if (accountInfo != null && view != null)
            {
                view.SetEmail(accountInfo.Email);
                view.SetUserId(accountInfo.Id);
                view.SetChangePasswordAvailable(accountInfo.HasPassword);
            }
        }

        private void OnCopyUserIdClicked()
        {
            if (view != null && view.TXT_UserID != null)
            {
                GUIUtility.systemCopyBuffer = view.TXT_UserID.text;
                DongChiMin.Shared.ToastData.Success("Copied!");
            }
        }

        private void OnDeleteAccountClicked()
        {
            if (deleteAccountView == null)
            {
                Debug.LogError("AccountController has no DeleteAccountView child.", this);
                return;
            }
            deleteAccountView.gameObject.SetActive(true);
            deleteAccountPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }

        private void OnChangePasswordClicked()
        {
            if (changePasswordView == null)
            {
                Debug.LogError("AccountController has no ChangePasswordView child.", this);
                return;
            }
            changePasswordView.gameObject.SetActive(true);
            changePasswordPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }

        private void OnLogoutClicked()
        {
            DongChiMin.Shared.ConfirmData.Ask("LOG OUT", "Are you sure you want to log out?", LogoutConfirmed, "LOG OUT");
        }

        private void LogoutConfirmed()
        {
            UserSession.ClearSession();
            // Account mở chồng lên menu chính hoặc Profile → đóng hết những gì đang mở phía dưới rồi mới về màn đăng nhập.
            // Đóng panel đang ẩn vẫn gọi onComplete ngay (BasePanel.Hide) nên chuỗi này an toàn với cả hai đường mở.
            void OpenLogin() => loginPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
            void CloseMenu()
            {
                if (menuPanelEvent != null) menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: OpenLogin));
                else OpenLogin();
            }
            accountPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () =>
            {
                if (profilePanelEvent != null)
                    profilePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: CloseMenu));
                else CloseMenu();
            }));
        }
    }

}
