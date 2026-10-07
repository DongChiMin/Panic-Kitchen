using PanicKitchen.UI;
using PanicKitchen.Data;
using UnityEngine;
using System.Threading.Tasks;

namespace PanicKitchen.Runtime
{
    public sealed class RegisterController : MonoBehaviour
    {
        [Header("View")]
        [SerializeField] private RegisterView view;

        [Header("Navigation Target (Optional)")]
        [SerializeField] private GameObject loginViewObject;
        [SerializeField] private GameObject mainMenuObject;

        private void OnEnable()
        {
            if (view == null) return;
            if (view.ErrorText != null) view.ErrorText.text = "";
            view.RegisterBtn?.onClick.AddListener(OnRegisterClicked);
            view.GoToLoginBtn?.onClick.AddListener(OnGoToLoginClicked);
        }

        private void OnDisable()
        {
            if (view == null) return;
            view.RegisterBtn?.onClick.RemoveListener(OnRegisterClicked);
            view.GoToLoginBtn?.onClick.RemoveListener(OnGoToLoginClicked);
        }

        private async void OnRegisterClicked()
        {
            if (view.ErrorText != null) view.ErrorText.text = "";
            string email = view.EmailInput?.text;
            string password = view.PasswordInput?.text;
            string confirm = view.ConfirmPasswordInput?.text;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                if (view.ErrorText != null) view.ErrorText.text = "Email and password cannot be empty.";
                return;
            }

            if (password != confirm)
            {
                if (view.ErrorText != null) view.ErrorText.text = "Passwords do not match.";
                return;
            }

            string username = email.Split('@')[0];
            try
            {
                var response = await AuthClient.RegisterAsync(email, password, username);
                if (response != null && !string.IsNullOrEmpty(response.AccessToken))
                {
                    PlayerPrefs.SetString("AccessToken", response.AccessToken);
                    PlayerPrefs.SetString("RefreshToken", response.RefreshToken);
                    PlayerPrefs.Save();

                    if (mainMenuObject != null)
                    {
                        mainMenuObject.SetActive(true);
                        view.gameObject.SetActive(false);
                    }
                }
            }
            catch (System.Exception ex)
            {
                if (view.ErrorText != null) view.ErrorText.text = ex.Message;
            }
        }

        private void OnGoToLoginClicked()
        {
            if (loginViewObject != null)
            {
                loginViewObject.SetActive(true);
                view.gameObject.SetActive(false);
            }
        }
    }
}
