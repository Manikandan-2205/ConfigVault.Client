namespace ConfigVault.ClientSdk;

public sealed class ConfigVaultClientOptions
{
    public const string SectionName = "ConfigVault";

    public string BaseUrl { get; set; } = string.Empty;

    // Server/Web app authentication (ClientId + Secret or mTLS Client Certificate)
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string? ClientCertThumbprint { get; set; }

    // Desktop Windows SSO authentication (returns ONLY IsClientVisible settings)
    public bool UseWindowsAuth { get; set; }
    public string? ApplicationCode { get; set; }
    public string? EnvironmentName { get; set; }

    // Optional key prefix filter (e.g., "Smtp")
    public string? Prefix { get; set; }

    // Resilient offline cache (Windows DPAPI CurrentUser)
    public string? CacheFilePath { get; set; }
    public TimeSpan CacheMaxAge { get; set; } = TimeSpan.FromHours(72);
    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromMinutes(5);
    public int MaxRetries { get; set; } = 3;
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(15);
}
