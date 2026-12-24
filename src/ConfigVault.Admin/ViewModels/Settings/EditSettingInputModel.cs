using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.Settings;

public sealed class EditSettingInputModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    public string? Value { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    [Required]
    public string ValueType { get; set; } = "string";

    public bool IsSecret { get; set; }
    public bool IsClientVisible { get; set; }
    public bool IsActive { get; set; }

    [StringLength(300)]
    public string? ChangeNote { get; set; }

    public int? FilterAppId { get; set; }
    public int? FilterEnvId { get; set; }
    public string? FilterSearch { get; set; }
    public bool IncludeInactive { get; set; }
}
