using System.ComponentModel.DataAnnotations;

namespace GameBackend.Application.DTOs.Auth;

public class RecoveryEmailRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;
}

public sealed class VerifyRecoveryOtpRequest : RecoveryEmailRequest
{
    [Required, RegularExpression("^[A-Za-z0-9]{8}$")]
    public string Otp { get; set; } = string.Empty;
}

public sealed class ResetRecoveryPasswordRequest : RecoveryEmailRequest
{
    [Required, StringLength(64, MinimumLength = 64)]
    public string ResetToken { get; set; } = string.Empty;

    // Limit UTF-8 length separately before BCrypt hashing (72-byte maximum).
    [Required, StringLength(72, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;

    [Required, Compare(nameof(NewPassword))]
    public string ConfirmPassword { get; set; } = string.Empty;
}
