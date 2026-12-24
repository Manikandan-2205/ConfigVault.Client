using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.Profile;

public sealed class ChangePasswordInputModel
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 12)]
    public string NewPassword { get; set; } = string.Empty;
}
