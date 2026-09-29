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

        [Header("Buttons")]
        public Button RegisterBtn;
        public Button GoToLoginBtn;
    }
}
