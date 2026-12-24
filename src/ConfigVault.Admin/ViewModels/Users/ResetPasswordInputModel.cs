using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.Users;

public sealed class ResetPasswordInputModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string NewPassword { get; set; } = string.Empty;
}
