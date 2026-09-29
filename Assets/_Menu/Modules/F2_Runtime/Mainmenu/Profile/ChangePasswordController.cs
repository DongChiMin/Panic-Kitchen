using PanicKitchen.Data;
using UnityEngine;

public class ChangePasswordController : MonoBehaviour
{
    [SerializeField] private ChangePasswordView view;

    private void OnEnable()
    {
        if (view == null) return;
        view.AcceptBtn?.onClick.AddListener(OnAcceptClicked);
        view.BackBtn?.onClick.AddListener(OnBackClicked);
        
        view.ClearFields();
    }

    private void OnDisable()
    {
        if (view == null) return;
        view.AcceptBtn?.onClick.RemoveListener(OnAcceptClicked);
        view.BackBtn?.onClick.RemoveListener(OnBackClicked);
    }

    private async void OnAcceptClicked()
    {
        string oldPass = view.OldPasswordInput?.text;
        string newPass = view.NewPasswordInput?.text;
        string confirmPass = view.ConfirmPasswordInput?.text;

        if (string.IsNullOrEmpty(oldPass) || string.IsNullOrEmpty(newPass))
        {
            SetNotification("Password fields cannot be empty", Color.red);
            return;
        }

        if (newPass != confirmPass)
        {
            SetNotification("New passwords do not match!", Color.red);
            return;
        }

        SetNotification("Updating password...", Color.yellow);

        bool success = await ProfileClient.ChangePasswordAsync(oldPass, newPass);
        if (success)
        {
            SetNotification("Password changed successfully!", Color.green);
            // Có thể tự động đóng sau 1-2 giây hoặc để user tự bấm Back
        }
        else
        {
            SetNotification("Failed to change password. Check old password.", Color.red);
        }
    }

    private void SetNotification(string msg, Color color)
    {
        if (view.NotificationText != null)
        {
            view.NotificationText.text = msg;
            view.NotificationText.color = color;
        }
    }

    private void OnBackClicked()
    {
        gameObject.SetActive(false);
    }
}
