using System;
using System.Text.RegularExpressions;
using PanicKitchen.Menu.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>
    /// Panel "Quên mật khẩu" (nằm trong LoginView.prefab, mặc định tắt), dùng API /api/auth/password-recovery:
    /// bước 1 nhập email → request-otp (mã 8 ký tự chữ + số, hạn 5 phút, 60s mới gửi lại);
    /// bước 2 nhập mã + mật khẩu mới + nhập lại → verify-otp lấy resetToken rồi reset-password.
    /// resetToken được giữ lại để nếu bước đặt mật khẩu lỗi (vd mật khẩu không hợp lệ) thì sửa và bấm lại,
    /// không phải xác thực mã lần nữa (mã chỉ dùng được một lần).
    /// </summary>
    public sealed class ForgotPasswordPopup : MonoBehaviour
    {
        private const int OtpLength = 8;
        private const int MinPasswordLength = 8; // khớp ResetRecoveryPasswordRequest ở backend
        private static readonly Regex OtpPattern = new Regex("^[A-Za-z0-9]{8}$", RegexOptions.Compiled);

        [Header("Inputs")]
        [SerializeField] private TMP_InputField _emailInput;
        [SerializeField] private GameObject _codeGroup;
        [SerializeField] private TMP_InputField _codeInput;
        [SerializeField] private GameObject _newPasswordGroup;
        [SerializeField] private TMP_InputField _newPasswordInput;
        [SerializeField] private GameObject _confirmPasswordGroup;
        [SerializeField] private TMP_InputField _confirmPasswordInput;

        [Header("Buttons")]
        [SerializeField] private Button _sendButton;
        [SerializeField] private TMP_Text _sendButtonLabel;
        [SerializeField] private Button _resetButton;
        [SerializeField] private Button _closeButton;

        [Header("Text")]
        [SerializeField] private TMP_Text _hint;

        /// <summary>Đặt lại thành công → trả email để panel Login điền sẵn.</summary>
        public event Action<string> PasswordReset;

        private string _resetToken;
        private string _verifiedEmail;
        private string _verifiedCode;

        private void Awake()
        {
            if (_sendButton != null) _sendButton.onClick.AddListener(OnSendClicked);
            if (_resetButton != null) _resetButton.onClick.AddListener(OnResetClicked);
            if (_closeButton != null) _closeButton.onClick.AddListener(Hide);
            if (_codeInput != null)
            {
                _codeInput.contentType = TMP_InputField.ContentType.Alphanumeric;
                _codeInput.characterLimit = OtpLength;
                _codeInput.onValidateInput += (_, _, c) => char.ToUpperInvariant(c);
            }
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
            ClearSecrets();
            SetStep(codeSent: false);
        }

        public void Hide()
        {
            ClearSecrets();
            gameObject.SetActive(false);
        }

        private void ClearSecrets()
        {
            _resetToken = null;
            _verifiedEmail = null;
            _verifiedCode = null;
            if (_codeInput != null) _codeInput.text = string.Empty;
            if (_newPasswordInput != null) _newPasswordInput.text = string.Empty;
            if (_confirmPasswordInput != null) _confirmPasswordInput.text = string.Empty;
        }

        private void SetStep(bool codeSent)
        {
            if (_codeGroup != null) _codeGroup.SetActive(codeSent);
            if (_newPasswordGroup != null) _newPasswordGroup.SetActive(codeSent);
            if (_confirmPasswordGroup != null) _confirmPasswordGroup.SetActive(codeSent);
            if (_resetButton != null) _resetButton.gameObject.SetActive(codeSent);
            if (_sendButtonLabel != null) _sendButtonLabel.text = codeSent ? "RESEND CODE" : "SEND CODE";
            if (_hint != null)
                _hint.text = codeSent
                    ? "Check your inbox (and spam folder) for the 8-character code. It expires in 5 minutes."
                    : "Enter your account email. We'll send you a verification code.";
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
                var response = await AuthClient.RequestPasswordRecoveryOtpAsync(email);
                if (this == null) return;
                // Mã mới thay mã cũ ở server → token/mã đã xác thực trước đó không còn giá trị.
                _resetToken = null;
                _verifiedCode = null;
                AuthFeedback.ShowSuccess(string.IsNullOrWhiteSpace(response?.message) ? "Verification code sent." : response.message);
                SetStep(codeSent: true);
            }
            catch (Exception ex)
            {
                AuthFeedback.ShowError(FriendlyRecovery(ex));
            }
            finally
            {
                if (this != null) _sendButton.interactable = true;
            }
        }

        private async void OnResetClicked()
        {
            string email = _emailInput.text.Trim();
            string code = _codeInput.text.Trim().ToUpperInvariant();
            string password = _newPasswordInput.text;
            string confirm = _confirmPasswordInput != null ? _confirmPasswordInput.text : password;

            if (!OtpPattern.IsMatch(code)) { AuthFeedback.ShowError($"Please enter the {OtpLength}-character code from the email."); return; }
            if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
            {
                AuthFeedback.ShowError($"New password must be at least {MinPasswordLength} characters.");
                return;
            }
            if (System.Text.Encoding.UTF8.GetByteCount(password) > 72) { AuthFeedback.ShowError("New password is too long."); return; }
            if (password != confirm) { AuthFeedback.ShowError("The two passwords don't match."); return; }

            _resetButton.interactable = false;
            try
            {
                // Mã chỉ xác thực được một lần: đã có token cho đúng email + mã này thì dùng lại.
                if (_resetToken == null || _verifiedEmail != email || _verifiedCode != code)
                {
                    var verified = await AuthClient.VerifyPasswordRecoveryOtpAsync(email, code);
                    if (this == null) return;
                    _resetToken = verified?.resetToken;
                    _verifiedEmail = email;
                    _verifiedCode = code;
                    if (string.IsNullOrEmpty(_resetToken)) throw new Exception("The verification code is invalid or expired.");
                }

                var response = await AuthClient.ResetRecoveredPasswordAsync(email, _resetToken, password, confirm);
                if (this == null) return;
                AuthFeedback.ShowSuccess(string.IsNullOrWhiteSpace(response?.message) ? "Password has been reset. Please log in." : response.message);
                PasswordReset?.Invoke(email);
                Hide();
            }
            catch (Exception ex)
            {
                // Token hết hạn/không hợp lệ → lần bấm sau xác thực lại (người chơi có thể phải gửi mã mới).
                if (ex is ApiRequestException api && api.StatusCode == 400) _resetToken = null;
                AuthFeedback.ShowError(FriendlyRecovery(ex));
            }
            finally
            {
                if (this != null) _resetButton.interactable = true;
            }
        }

        private static string FriendlyRecovery(Exception ex)
        {
            if (ex is ApiRequestException api)
            {
                if (api.StatusCode == 429) return "Please wait a minute before requesting another code.";
                if (api.StatusCode == 503) return "Password recovery is temporarily unavailable. Please try again later.";
                if (api.StatusCode == 400 && api.Message.Contains("don't use password"))
                    return "This account signs in with Google. Please use Google login.";
            }
            return AuthFeedback.Friendly(ex);
        }
    }
}
