using System;
using PanicKitchen.Menu.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>
    /// Panel "Quên mật khẩu" (nằm trong LoginView.prefab, mặc định tắt):
    /// bước 1 nhập email → gửi mã 6 số; bước 2 nhập mã + mật khẩu mới → đặt lại (API /auth/forgot-password, /auth/reset-password).
    /// </summary>
    public sealed class ForgotPasswordPopup : MonoBehaviour
    {
        [Header("Inputs")]
        [SerializeField] private TMP_InputField _emailInput;
        [SerializeField] private GameObject _codeGroup;
        [SerializeField] private TMP_InputField _codeInput;
        [SerializeField] private GameObject _newPasswordGroup;
        [SerializeField] private TMP_InputField _newPasswordInput;

        [Header("Buttons")]
        [SerializeField] private Button _sendButton;
        [SerializeField] private TMP_Text _sendButtonLabel;
        [SerializeField] private Button _resetButton;
        [SerializeField] private Button _closeButton;

        [Header("Text")]
        [SerializeField] private TMP_Text _hint;

        /// <summary>Đặt lại thành công → trả email để panel Login điền sẵn.</summary>
        public event Action<string> PasswordReset;

        private void Awake()
        {
            if (_sendButton != null) _sendButton.onClick.AddListener(OnSendClicked);
            if (_resetButton != null) _resetButton.onClick.AddListener(OnResetClicked);
            if (_closeButton != null) _closeButton.onClick.AddListener(Hide);
        }

        private void OnDestroy()
        {
            if (_sendButton != null) _sendButton.onClick.RemoveListener(OnSendClicked);
            if (_resetButton != null) _resetButton.onClick.RemoveListener(OnResetClicked);
            if (_closeButton != null) _closeButton.onClick.RemoveListener(Hide);
        }

        public void Show(string email)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (_emailInput != null) _emailInput.text = email ?? string.Empty;
            if (_codeInput != null) _codeInput.text = string.Empty;
            if (_newPasswordInput != null) _newPasswordInput.text = string.Empty;
            SetStep(codeSent: false);
        }

        public void Hide() => gameObject.SetActive(false);

        private void SetStep(bool codeSent)
        {
            if (_codeGroup != null) _codeGroup.SetActive(codeSent);
            if (_newPasswordGroup != null) _newPasswordGroup.SetActive(codeSent);
            if (_resetButton != null) _resetButton.gameObject.SetActive(codeSent);
            if (_sendButtonLabel != null) _sendButtonLabel.text = codeSent ? "RESEND CODE" : "SEND CODE";
            if (_hint != null)
                _hint.text = codeSent
                    ? "Check your inbox (and spam folder) for the 6-digit code, then choose a new password."
                    : "Enter your account email. We'll send you a 6-digit code.";
        }

        private async void OnSendClicked()
        {
            string email = _emailInput != null ? _emailInput.text.Trim() : string.Empty;
            if (!AuthFeedback.IsValidEmail(email))
            {
                AuthFeedback.ShowError("That doesn't look like a valid email. Example: name@example.com");
                return;
            }

            _sendButton.interactable = false;
            try
            {
                string message = await AuthClient.ForgotPasswordAsync(email);
                if (this == null) return;
                AuthFeedback.ShowSuccess(string.IsNullOrWhiteSpace(message) ? "Reset code sent." : message);
                SetStep(codeSent: true);
            }
            catch (Exception ex)
            {
                AuthFeedback.ShowError(AuthFeedback.Friendly(ex));
            }
            finally
            {
                if (this != null) _sendButton.interactable = true;
            }
        }

        private async void OnResetClicked()
        {
            string email = _emailInput.text.Trim();
            string code = _codeInput.text.Trim();
            string password = _newPasswordInput.text;
            if (code.Length != 6) { AuthFeedback.ShowError("Please enter the 6-digit code from the email."); return; }
            if (string.IsNullOrEmpty(password) || password.Length < AuthFeedback.MinPasswordLength)
            {
                AuthFeedback.ShowError($"New password must be at least {AuthFeedback.MinPasswordLength} characters.");
                return;
            }

            _resetButton.interactable = false;
            try
            {
                string message = await AuthClient.ResetPasswordAsync(email, code, password);
                if (this == null) return;
                AuthFeedback.ShowSuccess(string.IsNullOrWhiteSpace(message) ? "Password has been reset. Please log in." : message);
                PasswordReset?.Invoke(email);
                Hide();
            }
            catch (Exception ex)
            {
                AuthFeedback.ShowError(AuthFeedback.Friendly(ex));
            }
            finally
            {
                if (this != null) _resetButton.interactable = true;
            }
        }
    }
}
