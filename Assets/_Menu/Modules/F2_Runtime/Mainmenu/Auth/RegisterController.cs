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
            string email = view.EmailInput?.text;
            string password = view.PasswordInput?.text;
            string confirm = view.ConfirmPasswordInput?.text;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                Debug.LogWarning("[Register] Email and password cannot be empty.");
                return;
            }

            if (password != confirm)
            {
                Debug.LogError("[Register] Passwords do not match.");
                return;
            }

            // Mặc định username là phần đầu của email nếu không có trường nhập tên
            string username = email.Split('@')[0];

            var response = await AuthClient.RegisterAsync(email, password, username);
            if (response != null)
            {
                Debug.Log($"[Register] Success! Token: {response.AccessToken}");
                
                // Lưu token vào PlayerPrefs
                PlayerPrefs.SetString("AccessToken", response.AccessToken);
                PlayerPrefs.SetString("RefreshToken", response.RefreshToken);
                PlayerPrefs.Save();

                if (mainMenuObject != null)
                {
                    mainMenuObject.SetActive(true);
                    view.gameObject.SetActive(false);
                }
            }
            else
            {
                Debug.LogError("[Register] Failed to register.");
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
