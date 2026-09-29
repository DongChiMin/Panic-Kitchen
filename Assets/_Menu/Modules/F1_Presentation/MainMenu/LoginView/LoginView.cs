using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PanicKitchen.UI
{
    public sealed class LoginView : MonoBehaviour
    {
        [Header("Input Fields")]
        public TMP_InputField EmailInput;
        public TMP_InputField PasswordInput;

        [Header("Buttons")]
        public Button LoginBtn;
        public Button BackBtn;
        public Button GoToRegisterBtn;
        public Button GoogleLoginBtn;
    }
}
