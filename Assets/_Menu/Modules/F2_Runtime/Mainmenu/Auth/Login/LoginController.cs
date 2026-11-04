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


        private void OnEnable()
        {
            view.BTN_Login.onClick.AddListener(OnLoginClicked);
            view.BTN_GoogleLogin.onClick.AddListener(OnGoogleLoginClicked);
            view.BTN_GoToRegister.onClick.AddListener(OnGoToRegisterClicked);
            view.BTN_Back.onClick.AddListener(OnBackClicked);
        }

        private void OnDisable()
        {
            view.BTN_Login.onClick.RemoveListener(OnLoginClicked);
            view.BTN_GoogleLogin.onClick.RemoveListener(OnGoogleLoginClicked);
            view.BTN_GoToRegister.onClick.RemoveListener(OnGoToRegisterClicked);
            view.BTN_Back.onClick.RemoveListener(OnBackClicked);
        }

        private async void OnLoginClicked()
        {
            string email = view.IF_Email.text;
            string password = view.IF_Password.text;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                view.TXT_Error.text = "Please enter email and password.";
                return;
            }

            view.BTN_Login.interactable = false;
            view.BTN_GoogleLogin.interactable = false;
            view.TXT_Error.text = "Logging in...";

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
                view.TXT_Error.text = ex.Message;
            }
            finally
            {
                view.BTN_Login.interactable = true;
                view.BTN_GoogleLogin.interactable = true;
            }
        }

        private async void OnGoogleLoginClicked()
        {
            view.BTN_GoogleLogin.interactable = false;
            view.BTN_Login.interactable = false;
            view.TXT_Error.text = "Waiting for Google login...";

            string idToken = null;

            try
            {
                idToken = await GoogleOAuthPC.GetFirebaseIdTokenAsync();
                if (string.IsNullOrEmpty(idToken))
                {
                    view.TXT_Error.text = "Google login failed or cancelled.";
                    return;
                }

                view.TXT_Error.text = "Authenticating with server...";
                var response = await AuthClient.GoogleLoginAsync(idToken);
                HandleAuthResponse(response);
            }
            catch (ApiRequestException ex) when (ex.StatusCode == 403 && ex.Code == "account_pending_deletion")
            {
                await RestoreAndLoginAsync(null, null, idToken);
            }
            catch (System.Exception ex)
            {
                view.TXT_Error.text = ex.Message;
            }
            finally
            {
                view.BTN_GoogleLogin.interactable = true;
                view.BTN_Login.interactable = true;
            }
        }

        private async Task RestoreAndLoginAsync(string email, string password, string googleIdToken)
        {
            view.TXT_Error.text = string.Empty;
            if (!await ServerNotificationController.OfferAccountRestoreAsync()) return;
            try
            {
                view.TXT_Error.text = "Restoring your account...";
                await AuthClient.RestoreAccountAsync(email, password, googleIdToken);
                var response = string.IsNullOrEmpty(googleIdToken)
                    ? await AuthClient.LoginAsync(email, password)
                    : await AuthClient.GoogleLoginAsync(googleIdToken);
                HandleAuthResponse(response);
            }
            catch (System.Exception ex)
            {
                view.TXT_Error.text = ex.Message;
            }
        }

        private void HandleAuthResponse(AuthResponseDto response)
        {
            UserSession.CreateSession(response.AccessToken, response.RefreshToken, response.UserId, response.Username, response.Email, response.AvatarUrl);
            NavigateToMainMenu();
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
