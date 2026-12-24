using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.Account;

public sealed class MfaVerifyViewModel
{
    [Required(ErrorMessage = "Verification code is required.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Enter a valid 6-digit verification code.")]
    [Display(Name = "Verification Code")]
    public string Code { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
