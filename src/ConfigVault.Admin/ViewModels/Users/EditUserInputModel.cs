using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.Users;

public sealed class EditUserInputModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string DisplayName { get; set; } = string.Empty;

    [EmailAddress]
    [StringLength(200)]
    public string? Email { get; set; }

    [StringLength(184)]
    public string? WindowsSid { get; set; }

    public bool IsActive { get; set; }
    public int[]? GroupIds { get; set; }
}
