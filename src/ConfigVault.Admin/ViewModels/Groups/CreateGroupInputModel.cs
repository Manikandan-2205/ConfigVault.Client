using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.Groups;

public sealed class CreateGroupInputModel
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    public bool IsSystemAdmin { get; set; }
}
