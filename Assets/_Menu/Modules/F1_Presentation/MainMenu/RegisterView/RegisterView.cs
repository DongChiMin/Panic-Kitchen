using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PanicKitchen.UI
{
    public sealed class RegisterView : MonoBehaviour
    {
        [Header("Input Fields")]
        public TMP_InputField EmailInput;
        public TMP_InputField PasswordInput;
        public TMP_InputField ConfirmPasswordInput;
        public TMP_Text ErrorText;

        [Header("Buttons")]
        public Button RegisterBtn;
        public Button GoToLoginBtn;
    }
}
