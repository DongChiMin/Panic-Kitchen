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
            // Kiểm tra xem đã lưu AccessToken chưa, nếu có thì tự động vào thẳng Main Menu
            string savedToken = PlayerPrefs.GetString("AccessToken", "");
            if (!string.IsNullOrEmpty(savedToken))
            {
                Debug.Log($"[Login] Auto-login! Found token: {savedToken}");
                if (mainMenuObject != null)
                {
                    mainMenuObject.SetActive(true);
                    view.gameObject.SetActive(false);
                }
            }
        }

        private void OnEnable()
        {
            if (view == null) return;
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
            string email = view.EmailInput?.text;
            string password = view.PasswordInput?.text;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                Debug.LogWarning("[Login] Email and password cannot be empty.");
                return;
            }

            var response = await AuthClient.LoginAsync(email, password);
            HandleLoginResponse(response);
        }

        private void HandleLoginResponse(AuthResponseDto response)
        {
            if (response != null && !string.IsNullOrEmpty(response.AccessToken))
            {
                Debug.Log($"[Login] Success!");
                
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
                Debug.LogError("[Login] Failed to login.");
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

        private void OnGoogleLoginClicked()
        {
            Debug.Log("[Login] Chức năng Google Login trên PC (Windows) sẽ được cập nhật trong tương lai.");
            Debug.Log("[Login] Hướng đi: Sử dụng Firebase.Auth.FirebaseAuth.DefaultInstance.SignInWithProviderAsync(new GoogleAuthProvider())");
            
            // Khi làm thực tế với Firebase trên PC:
            // 1. Firebase sẽ tự động mở trình duyệt Web (Chrome, Edge) để bạn đăng nhập Google.
            // 2. Đăng nhập xong trình duyệt tự đóng, Unity nhận được FirebaseUser.
            // 3. Gọi user.TokenAsync(true) để lấy JWT token.
            // 4. Bắn token đó qua AuthClient.GoogleLoginAsync(idToken) của Server.
        }

        private void OnBackClicked()
        {
            // Back out to previous state, e.g., Title screen or exit app
            Debug.Log("[Login] Back clicked");
        }
    }
}
