using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AccountView : MonoBehaviour
{
    [SerializeField] private TMP_Text emailText;
    
    [SerializeField] private Button changePasswordBtn;
    [SerializeField] private Button logoutBtn;

    public TMP_Text EmailText => emailText;
    
    public Button ChangePasswordBtn => changePasswordBtn;
    public Button LogoutBtn => logoutBtn;

    public void SetEmail(string email)
    {
        if (emailText != null) emailText.text = email;
    }
}
