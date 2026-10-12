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

        [Header("Navigation Manager")]
        [SerializeField] private PanelController panelController;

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
            string email = view.IF_Email.text;
            string password = view.IF_Password.text;
            string confirmPassword = view.IF_ConfirmPassword.text;

            string username = "";

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                view.TXT_Error.text = "Please enter email and password.";
                return;
            }

            if (password != confirmPassword)
            {
                view.TXT_Error.text = "Passwords do not match.";
                return;
            }

            view.BTN_Register.interactable = false;
            view.TXT_Error.text = "Registering...";

            try
            {
                var response = await AuthClient.RegisterAsync(email, password, username);
                view.TXT_Error.text = "Registration successful!";
                UserSession.CreateSession(response.AccessToken, response.RefreshToken, response.UserId, response.Username, response.Email, response.AvatarUrl);
                panelController.SetOnMenu(MenuEnum.Main);
            }
            catch (System.Exception ex)
            {
                view.TXT_Error.text = ex.Message;
            }
            finally
            {
                view.BTN_Register.interactable = true;
            }
        }

        private void OnGoToLoginClicked()
        {
            if (panelController != null) panelController.SetOnAuthMenu(AuthMenu.Login);
        }
    }
}
