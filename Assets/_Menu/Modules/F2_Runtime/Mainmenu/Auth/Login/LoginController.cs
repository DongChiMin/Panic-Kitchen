using UnityEngine;
using System.Threading.Tasks;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class LoginController : MonoBehaviour
    {
        [Header("View")]
        [SerializeField] private LoginView view;
        [SerializeField] private MenuPanelEvent loginPanelEvent;
        [SerializeField] private MenuPanelEvent registerPanelEvent;
        [SerializeField] private MenuPanelEvent menuPanelEvent;
        [Tooltip("Panel ForgotPasswordPanel (con của LoginView, mặc định tắt).")]
        [SerializeField] private ForgotPasswordPopup forgotPasswordPopup;


        private void OnEnable()
        {
            view.BTN_Login.onClick.AddListener(OnLoginClicked);
            view.BTN_GoogleLogin.onClick.AddListener(OnGoogleLoginClicked);
            view.BTN_GoToRegister.onClick.AddListener(OnGoToRegisterClicked);
            view.BTN_Back.onClick.AddListener(OnBackClicked);
            if (view.BTN_ForgotPassword != null) view.BTN_ForgotPassword.onClick.AddListener(OnForgotPasswordClicked);
            if (forgotPasswordPopup != null) forgotPasswordPopup.PasswordReset += HandlePasswordReset;
        }

        private void OnForgotPasswordClicked()
        {
            if (forgotPasswordPopup != null) forgotPasswordPopup.Show(view.IF_Email.text.Trim());
        }

        // Đặt lại mật khẩu xong: điền sẵn email, xoá ô mật khẩu cũ.
        private void HandlePasswordReset(string email)
        {
            view.IF_Email.text = email;
            view.IF_Password.text = string.Empty;
        }

        private void OnDisable()
        {
            if (view.BTN_ForgotPassword != null) view.BTN_ForgotPassword.onClick.RemoveListener(OnForgotPasswordClicked);
            if (forgotPasswordPopup != null)
            {
                forgotPasswordPopup.PasswordReset -= HandlePasswordReset;
                forgotPasswordPopup.Hide();
            }
            view.BTN_Login.onClick.RemoveListener(OnLoginClicked);
            view.BTN_GoogleLogin.onClick.RemoveListener(OnGoogleLoginClicked);
            view.BTN_GoToRegister.onClick.RemoveListener(OnGoToRegisterClicked);
            view.BTN_Back.onClick.RemoveListener(OnBackClicked);
        }

        private async void OnLoginClicked()
        {
            string email = view.IF_Email.text.Trim();
            string password = view.IF_Password.text;

            if (string.IsNullOrEmpty(email))
            {
                AuthFeedback.ShowError("Please enter your email.");
                return;
            }

            if (!AuthFeedback.IsValidEmail(email))
            {
                AuthFeedback.ShowError("That doesn't look like a valid email. Example: name@example.com");
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                AuthFeedback.ShowError("Please enter your password.");
                return;
            }

            view.BTN_Login.interactable = false;
            view.BTN_GoogleLogin.interactable = false;
            var label = view.BTN_Login.GetComponentInChildren<TMPro.TMP_Text>(true);
            string originalLabel = label != null ? label.text : null;
            if (label != null) label.text = "Signing in…";

            try
            {
                var response = await AuthClient.LoginAsync(email, password);
                HandleAuthResponse(response);
            }
            catch (ApiRequestException ex) when (ex.StatusCode == 403 && ex.Code == "account_pending_deletion")
            {
                await RestoreAndLoginAsync(email, password, null);
            }
            catch (System.Exception ex)
            {
                AuthFeedback.ShowError(AuthFeedback.Friendly(ex));
            }
            finally
            {
                if (label != null) label.text = originalLabel;
                if (view != null)
                {
                    view.BTN_Login.interactable = true;
                    view.BTN_GoogleLogin.interactable = true;
                }
            }
        }

        private async void OnGoogleLoginClicked()
        {
            view.BTN_GoogleLogin.interactable = false;
            view.BTN_Login.interactable = false;
            var label = view.BTN_GoogleLogin.GetComponentInChildren<TMPro.TMP_Text>(true);
            string originalLabel = label != null ? label.text : null;
            if (label != null) label.text = "Waiting for Google…";

            string idToken = null;

            try
            {
                idToken = await GoogleOAuthPC.GetFirebaseIdTokenAsync();
                if (string.IsNullOrEmpty(idToken))
                {
                    AuthFeedback.ShowError("Google sign-in was cancelled or didn't finish. Please try again.");
                    return;
                }

                if (label != null) label.text = "Signing in…";
                var response = await AuthClient.GoogleLoginAsync(idToken);
                HandleAuthResponse(response);
            }
            catch (ApiRequestException ex) when (ex.StatusCode == 403 && ex.Code == "account_pending_deletion")
            {
                await RestoreAndLoginAsync(null, null, idToken);
            }
            catch (System.Exception ex)
            {
                AuthFeedback.ShowError(AuthFeedback.Friendly(ex));
            }
            finally
            {
                if (label != null) label.text = originalLabel;
                if (view != null)
                {
                    view.BTN_Login.interactable = true;
                    view.BTN_GoogleLogin.interactable = true;
                }
            }
        }

        private async Task RestoreAndLoginAsync(string email, string password, string googleIdToken)
        {
            if (!await ServerNotificationController.OfferAccountRestoreAsync()) return;
            try
            {
                AuthFeedback.ShowSuccess("Restoring your account...");
                await AuthClient.RestoreAccountAsync(email, password, googleIdToken);
                var response = string.IsNullOrEmpty(googleIdToken)
                    ? await AuthClient.LoginAsync(email, password)
                    : await AuthClient.GoogleLoginAsync(googleIdToken);
                HandleAuthResponse(response);
            }
            catch (System.Exception ex)
            {
                AuthFeedback.ShowError(AuthFeedback.Friendly(ex));
            }
        }

        private void HandleAuthResponse(AuthResponseDto response)
        {
            // Phản hồi đăng nhập của phiên Play đã Stop (Domain Reload tắt nên await vẫn chạy tiếp): không tạo session/điều hướng.
            if (this == null) return;
            UserSession.CreateSession(response.AccessToken, response.RefreshToken, response.UserId, response.Username, response.Email, response.AvatarUrl);
            NavigateToMainMenu();
            TutorialLauncher.OfferToNewAccount(response.IsNewAccount);
            _ = CheckLobbyRecoveryAsync();
        }

        private static async Task CheckLobbyRecoveryAsync()
        {
            try
            {
                var lobby = await LobbyApiClient.GetCurrentLobbyAsync();
                if (lobby == null) return;
                await ServerNotificationController.OfferLobbyRecoveryAsync(lobby);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[LoginController] Lobby recovery lookup failed: {ex.Message}");
            }
        }

        private void NavigateToMainMenu()
        {
            loginPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }

        private void OnGoToRegisterClicked()
        {
            loginPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => registerPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }

        private void OnBackClicked() 
        { 
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.QuitGame();
            }
            else
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
    }
}
