using DongChiMin.Shared;
using TMPro;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.UI;


namespace PanicKitchen.Menu.Presentation
{
    public class AccountView : BasePanel
    {
        [Header("View")]
        [SerializeField] private TMP_Text txt_email;
        [SerializeField] private TMP_Text txt_userID;

        [Header("Button")]
        [SerializeField] private Button btn_Logout;
        [SerializeField] private Button btn_DeleteAccount;
        [SerializeField] private Button btn_ChangePassword;
        [SerializeField] private Button btn_CopyUserID;
        [SerializeField] private Button btn_Back;

        public TMP_Text TXT_Email => txt_email;
        public TMP_Text TXT_UserID => txt_userID;
        public Button BTN_Logout => btn_Logout;
        public Button BTN_DeleteAccount => btn_DeleteAccount;
        public Button BTN_ChangePassword => btn_ChangePassword;
        public Button BTN_Copy => btn_CopyUserID;
        public Button BTN_Back => btn_Back;

        public void SetChangePasswordAvailable(bool available)
        {
            if (btn_ChangePassword != null)
                btn_ChangePassword.gameObject.SetActive(available);
        }


        public void SetEmail(string email)
        {
            if (txt_email != null) txt_email.text = email;
        }

        public void SetUserId(string userId)
        {
            if (txt_userID != null) txt_userID.text = userId;
        }
    }

}
