using PanicKitchen.UI;
using PanicKitchen.Data;
using UnityEngine;
using System.Threading.Tasks;

namespace PanicKitchen.Runtime
{
    public sealed class LoginController : MonoBehaviour
    {
        [Header("View")]
        [SerializeField] private LoginView view;

        [Header("Navigation Target (Optional)")]
        [SerializeField] private GameObject registerViewObject;
        [SerializeField] private GameObject mainMenuObject;

        private void Start()
        {
            if (!string.IsNullOrEmpty(PlayerPrefs.GetString("AccessToken", "")))
                NavigateToMainMenu();
        }

        private void OnEnable()
        {
            if (view == null) return;
            if (view.ErrorText != null) view.ErrorText.text = "";
            view.LoginBtn?.onClick.AddListener(OnLoginClicked);
            view.GoToRegisterBtn?.onClick.AddListener(OnGoToRegisterClicked);
            view.GoogleLoginBtn?.onClick.AddListener(OnGoogleLoginClicked);
            view.BackBtn?.onClick.AddListener(OnBackClicked);
        }

        private void OnDisable()
        {
            if (view == null) return;
            view.LoginBtn?.onClick.RemoveListener(OnLoginClicked);
            view.GoToRegisterBtn?.onClick.RemoveListener(OnGoToRegisterClicked);
            view.GoogleLoginBtn?.onClick.RemoveListener(OnGoogleLoginClicked);
            view.BackBtn?.onClick.RemoveListener(OnBackClicked);
        }

        private async void OnLoginClicked()
        {
            if (view.ErrorText != null) view.ErrorText.text = "";
            string email = view.EmailInput?.text;
            string password = view.PasswordInput?.text;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                if (view.ErrorText != null) view.ErrorText.text = "Email and password cannot be empty.";
                return;
            }

            try
            {
                var response = await AuthClient.LoginAsync(email, password);
                HandleAuthResponse(response);
            }
            catch (System.Exception ex)
            {
                if (view.ErrorText != null) view.ErrorText.text = ex.Message;
            }
        }

        private async void OnGoogleLoginClicked()
        {
            if (view.ErrorText != null) view.ErrorText.text = "";
            try
            {
                var firebaseToken = await GoogleOAuthPC.GetFirebaseIdTokenAsync();
                if (string.IsNullOrEmpty(firebaseToken))
                {
                    if (view.ErrorText != null) view.ErrorText.text = "Failed to get Firebase token.";
                    return;
                }

                var response = await AuthClient.GoogleLoginAsync(firebaseToken);
                HandleAuthResponse(response);
            }
            catch (System.Exception ex)
            {
                if (view.ErrorText != null) view.ErrorText.text = ex.Message;
            }
        }

        private void HandleAuthResponse(AuthResponseDto response)
        {
            if (response != null && !string.IsNullOrEmpty(response.AccessToken))
            {
                PlayerPrefs.SetString("AccessToken", response.AccessToken);
                PlayerPrefs.SetString("RefreshToken", response.RefreshToken);
                PlayerPrefs.Save();
                NavigateToMainMenu();
            }
            else
            {
                // Bỏ log error để sạch console
                // Debug.LogError("[Login] Authentication failed.");
            }
        }

        private void NavigateToMainMenu()
        {
            if (mainMenuObject != null)
            {
                mainMenuObject.SetActive(true);
                view.gameObject.SetActive(false);
            }
        }

        private void OnGoToRegisterClicked()
        {
            if (registerViewObject != null)
            {
                registerViewObject.SetActive(true);
                view.gameObject.SetActive(false);
            }
        }

        private void OnBackClicked() { }
    }
}
