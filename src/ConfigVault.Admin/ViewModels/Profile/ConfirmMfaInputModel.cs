using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.Profile;

public sealed class ConfirmMfaInputModel
{
    [Required]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Enter a valid 6-digit verification code.")]
    public string Code { get; set; } = string.Empty;
}
