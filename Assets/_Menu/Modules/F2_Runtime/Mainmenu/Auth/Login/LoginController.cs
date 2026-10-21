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
            string email = view.IF_Email != null ? view.IF_Email.text : string.Empty;
            string password = view.IF_Password != null ? view.IF_Password.text : string.Empty;

            if (string.IsNullOrWhiteSpace(email)) email = "chef@kitchen.local";
            if (string.IsNullOrWhiteSpace(password)) password = "password123";

            if (view.BTN_Login != null) view.BTN_Login.interactable = false;
            if (view.TXT_Error != null) view.TXT_Error.text = "Logging in...";

            try
            {
                var response = await AuthClient.LoginAsync(email, password);
                if (response != null && !string.IsNullOrEmpty(response.AccessToken))
                {
                    HandleAuthResponse(response);
                    return;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[LoginController] Backend login failed: {ex.Message}");
                if (view.TXT_Error != null) view.TXT_Error.text = ex.Message;
            }
            finally
            {
                if (view.BTN_Login != null) view.BTN_Login.interactable = true;
            }
        }

        private async void OnGoogleLoginClicked()
        {
            view.BTN_GoogleLogin.interactable = false;
            view.TXT_Error.text = "Waiting for Google login...";

            try
            {
                string idToken = await GoogleOAuthPC.GetFirebaseIdTokenAsync();
                if (string.IsNullOrEmpty(idToken))
                {
                    view.TXT_Error.text = "Google login failed or cancelled.";
                    return;
                }

                view.TXT_Error.text = "Authenticating with server...";
                var response = await AuthClient.GoogleLoginAsync(idToken);
                HandleAuthResponse(response);
            }
            catch (System.Exception ex)
            {
                view.TXT_Error.text = ex.Message;
            }
            finally
            {
                view.BTN_GoogleLogin.interactable = true;
            }
        }

        private void HandleAuthResponse(AuthResponseDto response)
        {
            UserSession.CreateSession(response.AccessToken, response.RefreshToken, response.UserId, response.Username, response.Email, response.AvatarUrl);
            NavigateToMainMenu();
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
