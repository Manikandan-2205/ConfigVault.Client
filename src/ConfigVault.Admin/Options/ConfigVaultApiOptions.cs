using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.Options;

public sealed class ConfigVaultApiOptions
{
    public const string SectionName = "ConfigVaultApi";

    [Required]
    [Url]
    public string BaseUrl { get; set; } = string.Empty;

    [Range(5, 120)]
    public int TimeoutSeconds { get; set; } = 20;
}
