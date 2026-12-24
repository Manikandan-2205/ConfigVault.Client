using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.Applications;

public sealed class CreateApplicationInputModel
{
    [Required]
    [StringLength(50)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}
