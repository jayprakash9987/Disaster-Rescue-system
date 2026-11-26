using System.ComponentModel.DataAnnotations;

namespace DisasterRescueSystem.Models;

public sealed class VerifyEmailOtpViewModel
{
    [Required]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Enter the six-digit verification code.")]
    [Display(Name = "Verification code")]
    public string Code { get; set; } = string.Empty;
}
