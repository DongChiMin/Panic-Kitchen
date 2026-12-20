using UnityEngine;
using System.Threading.Tasks;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Core;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class RegisterController : MonoBehaviour
    {
        [Header("View")]
        [SerializeField] private RegisterView view;
        [SerializeField] private MenuPanelEvent registerPanelEvent;
        [SerializeField] private MenuPanelEvent loginPanelEvent;
        [SerializeField] private MenuPanelEvent menuPanelEvent;


        private void OnEnable()
        {
            view.BTN_Register.onClick.AddListener(OnRegisterClicked);
            view.BTN_GoToLogin.onClick.AddListener(OnGoToLoginClicked);
        }

        private void OnDisable()
        {
            view.BTN_Register.onClick.RemoveListener(OnRegisterClicked);
            view.BTN_GoToLogin.onClick.RemoveListener(OnGoToLoginClicked);
        }

        private async void OnRegisterClicked()
        {
            string email = view.IF_Email.text.Trim();
            string password = view.IF_Password.text;
            string confirmPassword = view.IF_ConfirmPassword.text;

            string username = "";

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
                AuthFeedback.ShowError("Please create a password.");
                return;
            }

            if (password.Length < AuthFeedback.MinPasswordLength)
            {
                AuthFeedback.ShowError($"Password must be at least {AuthFeedback.MinPasswordLength} characters.");
                return;
            }

            if (string.IsNullOrEmpty(confirmPassword))
            {
                AuthFeedback.ShowError("Please re-enter your password to confirm it.");
                return;
            }

            if (password != confirmPassword)
            {
                AuthFeedback.ShowError("The two passwords don't match. Please check and try again.");
                return;
            }

            view.BTN_Register.interactable = false;
            var label = view.BTN_Register.GetComponentInChildren<TMPro.TMP_Text>(true);
            string originalLabel = label != null ? label.text : null;
            if (label != null) label.text = "Creating account…";

            try
            {
                var response = await AuthClient.RegisterAsync(email, password, username);
                AuthFeedback.ShowSuccess("Account created! Welcome aboard.");
                UserSession.CreateSession(response.AccessToken, response.RefreshToken, response.UserId, response.Username, response.Email, response.AvatarUrl);
                registerPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => menuPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
                TutorialLauncher.OfferToNewAccount(response.IsNewAccount);
            }
            catch (System.Exception ex)
            {
                AuthFeedback.ShowError(AuthFeedback.Friendly(ex));
            }
            finally
            {
                if (label != null) label.text = originalLabel;
                if (view != null) view.BTN_Register.interactable = true;
            }
        }

        private void OnGoToLoginClicked()
        {
            registerPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => loginPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }
    }
}
