using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DongChiMin.Shared;

namespace PanicKitchen.Menu.Presentation
{
    public sealed class LoginView : BasePanel
    {
        [Header("Input Fields")]
        [SerializeField] private TMP_InputField if_email;
        [SerializeField] private TMP_InputField if_password;

        [Header("Buttons")]
        [SerializeField] private Button btn_login;
        [SerializeField] private Button btn_back;
        [SerializeField] private Button btn_goToRegister;
        [SerializeField] private Button btn_googleLogin;
        [Tooltip("Nút \"Forgot password?\" mở ForgotPasswordPanel.")]
        [SerializeField] private Button btn_forgotPassword;

        public TMP_InputField IF_Email => if_email;
        public TMP_InputField IF_Password => if_password;
        public Button BTN_Login => btn_login;
        public Button BTN_Back => btn_back;
        public Button BTN_GoToRegister => btn_goToRegister;
        public Button BTN_GoogleLogin => btn_googleLogin;
        public Button BTN_ForgotPassword => btn_forgotPassword;
    }
}
