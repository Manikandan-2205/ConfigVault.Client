using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.Users;

public sealed class CreateUserInputModel
{
    [Required]
    [StringLength(100)]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string DisplayName { get; set; } = string.Empty;

    [EmailAddress]
    [StringLength(200)]
    public string? Email { get; set; }

    [StringLength(200)]
    public string? Password { get; set; }

    [StringLength(184)]
    public string? WindowsSid { get; set; }

    public int[]? GroupIds { get; set; }
}
