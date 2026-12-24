using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.Settings;

public sealed class CreateSettingInputModel
{
    [Range(1, int.MaxValue)]
    public int ApplicationId { get; set; }

    [Range(1, int.MaxValue)]
    public int EnvironmentId { get; set; }

    [Required]
    [StringLength(200)]
    public string KeyName { get; set; } = string.Empty;

    [Required]
    public string Value { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required]
    public string ValueType { get; set; } = "string";

    public bool IsSecret { get; set; } = true;
    public bool IsClientVisible { get; set; }

    [StringLength(300)]
    public string? ChangeNote { get; set; }
}
