using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ConfigVault.ClientSdk.Configuration;

public sealed class ConfigVaultConfigurationSource(
    ConfigVaultClientOptions options,
    ILogger? logger = null) : IConfigurationSource
{
    public IConfigurationProvider Build(IConfigurationBuilder builder) =>
        new ConfigVaultConfigurationProvider(options, logger);
}
