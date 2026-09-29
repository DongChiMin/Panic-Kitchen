using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChangePasswordView : MonoBehaviour
{
    [SerializeField] private TMP_InputField oldPasswordInput;
    [SerializeField] private TMP_InputField newPasswordInput;
    [SerializeField] private TMP_InputField confirmPasswordInput;
    [SerializeField] private TMP_Text notificationText;

    [SerializeField] private Button acceptBtn;
    [SerializeField] private Button backBtn;

    public TMP_InputField OldPasswordInput => oldPasswordInput;
    public TMP_InputField NewPasswordInput => newPasswordInput;
    public TMP_InputField ConfirmPasswordInput => confirmPasswordInput;
    public TMP_Text NotificationText => notificationText;

    public Button AcceptBtn => acceptBtn;
    public Button BackBtn => backBtn;

    public void ClearFields()
    {
        if (oldPasswordInput != null) oldPasswordInput.text = "";
        if (newPasswordInput != null) newPasswordInput.text = "";
        if (confirmPasswordInput != null) confirmPasswordInput.text = "";
        if (notificationText != null) notificationText.text = "";
    }
}
