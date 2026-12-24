using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.ApiClients;

public sealed class EditApiClientInputModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(64)]
    public string? CertThumbprint { get; set; }

    [StringLength(500)]
    public string? AllowedIps { get; set; }

    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; }
}
