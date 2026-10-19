using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace PanicKitchen.Menu.Presentation
{
    public class ChangePasswordView : BasePanel
    {
        [Header("View")]
        [SerializeField] private TMP_InputField if_oldpass;
        [SerializeField] private TMP_InputField if_newpass;
        [SerializeField] private TMP_InputField if_comfirm;
        [SerializeField] private TMP_Text txt_message;

        [Header("Button")]
        [SerializeField] private Button btn_change;
        [SerializeField] private Button btn_back;

        public TMP_InputField IF_OldPass => if_oldpass;
        public TMP_InputField IF_NewPass => if_newpass;
        public TMP_InputField IF_Comfirm => if_comfirm;
        public TMP_Text TXT_Message => txt_message;
        public Button BTN_Change => btn_change;
        public Button BTN_Back => btn_back;

        public override void Show()
        {
            ClearFields();
            base.Show();
        }

        public void ClearFields()
        {
            if (if_oldpass != null) if_oldpass.text = null;
            if (if_newpass != null) if_newpass.text = null;
            if (if_comfirm != null) if_comfirm.text = null;
            if (txt_message != null) txt_message.text = null;
        }
    }

}
