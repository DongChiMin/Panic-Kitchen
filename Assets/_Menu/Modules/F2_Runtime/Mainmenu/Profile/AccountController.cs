using PanicKitchen.Data;
using UnityEngine;

public class AccountController : MonoBehaviour
{
    [SerializeField] private AccountView view;
    [SerializeField] private GameObject changePasswordViewObject;

    private void OnEnable()
    {
        if (view == null) return;
        view.ChangePasswordBtn?.onClick.AddListener(OnChangePasswordClicked);
        view.LogoutBtn?.onClick.AddListener(OnLogoutClicked);
        
        if (changePasswordViewObject != null) changePasswordViewObject.SetActive(false);

        LoadAccountInfoAsync();
    }

    private void OnDisable()
    {
        if (view == null) return;
        view.ChangePasswordBtn?.onClick.RemoveListener(OnChangePasswordClicked);
        view.LogoutBtn?.onClick.RemoveListener(OnLogoutClicked);
    }

    private async void LoadAccountInfoAsync()
    {
        var profile = await ProfileClient.GetProfileAsync();
        if (profile != null)
        {
            view.SetEmail(profile.Email);
            
            // Ẩn nút Change Password nếu tài khoản Google (không có password)
            if (view.ChangePasswordBtn != null)
                view.ChangePasswordBtn.gameObject.SetActive(profile.HasPassword);
        }
    }

    private void OnChangePasswordClicked()
    {
        if (changePasswordViewObject != null)
        {
            changePasswordViewObject.SetActive(true);
        }
    }

    private void OnLogoutClicked()
    {
        PlayerPrefs.DeleteKey("AccessToken");
        PlayerPrefs.DeleteKey("RefreshToken");
        PlayerPrefs.Save();

        Transform parent = transform.parent;
        if (parent != null) parent.gameObject.SetActive(false);
        
        GameEvents.OnUserLoggedOut?.Invoke();
    }
}
