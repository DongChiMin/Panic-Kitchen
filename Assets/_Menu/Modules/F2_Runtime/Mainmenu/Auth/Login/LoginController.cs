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

            try
            {
                var response = await AuthClient.LoginAsync(email, password);
                HandleAuthResponse(response);
            }
            catch (System.Exception ex)
            {
                AuthFeedback.ShowError(AuthFeedback.Friendly(ex));
            }
            finally
            {
                view.BTN_Login.interactable = true;
            }
        }

        private async void OnGoogleLoginClicked()
        {
            view.BTN_GoogleLogin.interactable = false;

            try
            {
                string idToken = await GoogleOAuthPC.GetFirebaseIdTokenAsync();
                if (string.IsNullOrEmpty(idToken))
                {
                    AuthFeedback.ShowError("Google sign-in was cancelled or didn't finish. Please try again.");
                    return;
                }

                var response = await AuthClient.GoogleLoginAsync(idToken);
                HandleAuthResponse(response);
            }
            catch (System.Exception ex)
            {
                AuthFeedback.ShowError(AuthFeedback.Friendly(ex));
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
