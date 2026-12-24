using ConfigVault.ClientSdk.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ConfigVault.ClientSdk.Configuration;

public sealed class ConfigVaultConfigurationProvider : ConfigurationProvider, IDisposable
{
    private readonly ConfigVaultClientOptions _options;
    private readonly ConfigVaultClient _client;
    private readonly ILogger? _logger;
    private readonly Timer? _refreshTimer;

    public ConfigVaultConfigurationProvider(ConfigVaultClientOptions options, ILogger? logger = null)
    {
        _options = options;
        _logger = logger;
        _client = new ConfigVaultClient(options, logger: logger);

        if (options.RefreshInterval > TimeSpan.Zero)
        {
            _refreshTimer = new Timer(_ => _ = RefreshSafeAsync(), null, options.RefreshInterval, options.RefreshInterval);
        }
    }

    public override void Load()
    {
        var values = _client.LoadAllAsync().GetAwaiter().GetResult();
        Data = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in values)
        {
            Data[kv.Key] = kv.Value;
        }
    }

    private async Task RefreshSafeAsync()
    {
        try
        {
            var values = await _client.LoadAllAsync();
            var next = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in values)
            {
                next[kv.Key] = kv.Value;
            }

            Data = next;
            OnReload();
        }
        catch (ConfigVaultAccessDeniedException ex)
        {
            _logger?.LogCritical(ex, "ConfigVault revoked access during background refresh. Clearing in-memory configuration.");
            Data = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            OnReload();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "ConfigVault background refresh failed; keeping previous values.");
        }
    }

    public void Dispose()
    {
        _refreshTimer?.Dispose();
        _client.Dispose();
    }
}
