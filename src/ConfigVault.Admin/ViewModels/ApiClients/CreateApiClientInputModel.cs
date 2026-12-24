using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.ApiClients;

public sealed class CreateApiClientInputModel
{
    [Required]
    [StringLength(100)]
    public string ClientId { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int ApplicationId { get; set; }

    [Range(1, int.MaxValue)]
    public int EnvironmentId { get; set; }

    public bool GenerateSecret { get; set; } = true;

    [StringLength(64)]
    public string? CertThumbprint { get; set; }

    [StringLength(500)]
    public string? AllowedIps { get; set; }

    public DateTime? ExpiresAt { get; set; }
}
