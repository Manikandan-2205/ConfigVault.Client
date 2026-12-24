using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ConfigVault.ClientSdk.Configuration;

public static class ConfigVaultConfigurationExtensions
{
    /// <summary>
    /// Adds ConfigVault as an ASP.NET Core / Generic Host IConfiguration provider with DPAPI cache fallback.
    /// </summary>
    public static IConfigurationBuilder AddConfigVault(
        this IConfigurationBuilder builder,
        Action<ConfigVaultClientOptions> configure,
        ILogger? logger = null)
    {
        var options = new ConfigVaultClientOptions();
        configure(options);
        return builder.Add(new ConfigVaultConfigurationSource(options, logger));
    }
}
