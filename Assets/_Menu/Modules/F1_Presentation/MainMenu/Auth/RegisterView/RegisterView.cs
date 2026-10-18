using DongChiMin.Shared;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PanicKitchen.Menu.Presentation
{
    public sealed class RegisterView : BasePanel
    {
        [Header("Input Fields")]
        [SerializeField] private TMP_InputField if_email;
        [SerializeField] private TMP_InputField if_password;
        [SerializeField] private TMP_InputField if_confirmPassword;
        [SerializeField] private TMP_Text txt_error;

        [Header("Buttons")]
        [SerializeField] private Button btn_register;
        [SerializeField] private Button btn_goToLogin;

        public TMP_InputField IF_Email => if_email;
        public TMP_InputField IF_Password => if_password;
        public TMP_InputField IF_ConfirmPassword => if_confirmPassword;
        public TMP_Text TXT_Error => txt_error;
        public Button BTN_Register => btn_register;
        public Button BTN_GoToLogin => btn_goToLogin;
    }
}
