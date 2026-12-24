using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ConfigVault.ClientSdk.Caching;
using ConfigVault.ClientSdk.Models;
using Microsoft.Extensions.Logging;

namespace ConfigVault.ClientSdk.Http;

/// <summary>
/// Thread-safe ConfigVault client handling login, JWT caching, retry with backoff,
/// encrypted DPAPI offline fallback (72h), and immediate cache wipe on 401/403.
/// </summary>
public sealed class ConfigVaultClient : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ConfigVaultClientOptions _options;
    private readonly HttpClient _http;
    private readonly bool _ownsHttpClient;
    private readonly IConfigCache? _cache;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    private string? _accessToken;
    private DateTimeOffset _tokenExpiresAt = DateTimeOffset.MinValue;

    public ConfigVaultClient(
        ConfigVaultClientOptions options,
        HttpClient? httpClient = null,
        IConfigCache? cache = null,
        ILogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(options.BaseUrl))
        {
            throw new ArgumentException("ConfigVault BaseUrl is required.", nameof(options));
        }

        _options = options;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        if (httpClient is not null)
        {
            _http = httpClient;
            _ownsHttpClient = false;
        }
        else
        {
            var handler = new HttpClientHandler
            {
                UseDefaultCredentials = options.UseWindowsAuth
            };
            _http = new HttpClient(handler)
            {
                BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/"),
                Timeout = options.RequestTimeout
            };
            _ownsHttpClient = true;
        }

        var cacheKey = options.ClientId ?? $"{options.ApplicationCode}_{options.EnvironmentName}";
        if (cache is not null)
        {
            _cache = cache;
        }
        else if (OperatingSystem.IsWindows())
        {
            _cache = new DpapiConfigCache(options.CacheFilePath ?? DpapiConfigCache.GetDefaultPath(cacheKey));
        }
    }

    public async Task<Dictionary<string, string>> LoadAllAsync(CancellationToken ct = default)
    {
        try
        {
            var token = await EnsureTokenAsync(ct);
            var url = string.IsNullOrWhiteSpace(_options.Prefix)
                ? "api/v1/config"
                : $"api/v1/config?prefix={Uri.EscapeDataString(_options.Prefix)}";

            var response = await SendWithRetryAsync(async () =>
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                return await _http.SendAsync(req, ct);
            }, ct);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                // Access refused is NOT a network fault: wipe cache immediately and fail closed.
                _accessToken = null;
                _cache?.Clear();
                _logger.LogCritical("ConfigVault refused access (HTTP {StatusCode}). Local cache cleared.", (int)response.StatusCode);
                throw new ConfigVaultAccessDeniedException(
                    $"ConfigVault refused access (HTTP {(int)response.StatusCode}). Local cache cleared.",
                    (int)response.StatusCode);
            }

            response.EnsureSuccessStatusCode();
            var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<List<ConfigValueDto>>>(JsonOptions, ct);
            if (envelope is null || !envelope.Success || envelope.Data is null)
            {
                throw new InvalidOperationException(envelope?.Message ?? "Invalid ConfigVault response envelope.");
            }

            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in envelope.Data)
            {
                dict[entry.Key] = entry.Value;
            }

            _cache?.Save(dict);
            return dict;
        }
        catch (ConfigVaultAccessDeniedException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            var cached = _cache?.Load(_options.CacheMaxAge);
            if (cached is not null)
            {
                _logger.LogWarning(ex, "ConfigVault API unreachable; serving encrypted local cache (max age {MaxAge}).", _options.CacheMaxAge);
                return cached;
            }

            throw;
        }
    }

    public async Task<string?> GetValueAsync(string key, CancellationToken ct = default)
    {
        var token = await EnsureTokenAsync(ct);
        var url = $"api/v1/config/{Uri.EscapeDataString(key)}";

        var response = await SendWithRetryAsync(async () =>
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return await _http.SendAsync(req, ct);
        }, ct);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            _accessToken = null;
            _cache?.Clear();
            throw new ConfigVaultAccessDeniedException(
                $"ConfigVault refused access (HTTP {(int)response.StatusCode}). Local cache cleared.",
                (int)response.StatusCode);
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<ConfigValueDto>>(JsonOptions, ct);
        return envelope?.Data?.Value;
    }

    private async Task<string> EnsureTokenAsync(CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(_accessToken) && _tokenExpiresAt > DateTimeOffset.UtcNow.AddSeconds(60))
        {
            return _accessToken;
        }

        await _tokenLock.WaitAsync(ct);
        try
        {
            if (!string.IsNullOrEmpty(_accessToken) && _tokenExpiresAt > DateTimeOffset.UtcNow.AddSeconds(60))
            {
                return _accessToken;
            }

            HttpResponseMessage response;
            if (_options.UseWindowsAuth)
            {
                response = await SendWithRetryAsync(
                    () => _http.PostAsJsonAsync("api/v1/auth/windows", new
                    {
                        applicationCode = _options.ApplicationCode,
                        environmentName = _options.EnvironmentName
                    }, JsonOptions, ct),
                    ct);
            }
            else
            {
                response = await SendWithRetryAsync(
                    () => _http.PostAsJsonAsync("api/v1/auth/token", new
                    {
                        clientId = _options.ClientId,
                        clientSecret = _options.ClientSecret
                    }, JsonOptions, ct),
                    ct);
            }

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                _cache?.Clear();
                throw new ConfigVaultAccessDeniedException(
                    $"ConfigVault authentication rejected (HTTP {(int)response.StatusCode}). Local cache cleared.",
                    (int)response.StatusCode);
            }

            response.EnsureSuccessStatusCode();
            var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<TokenResponse>>(JsonOptions, ct);
            if (envelope is null || !envelope.Success || envelope.Data is null)
            {
                throw new InvalidOperationException(envelope?.Message ?? "Failed to acquire JWT token from ConfigVault.");
            }

            _accessToken = envelope.Data.AccessToken;
            _tokenExpiresAt = envelope.Data.ExpiresAt;
            return _accessToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    private async Task<HttpResponseMessage> SendWithRetryAsync(
        Func<Task<HttpResponseMessage>> action,
        CancellationToken ct)
    {
        Exception? lastError = null;
        for (var attempt = 0; attempt <= _options.MaxRetries; attempt++)
        {
            try
            {
                var response = await action();
                if ((int)response.StatusCode >= 500 && attempt < _options.MaxRetries)
                {
                    response.Dispose();
                    await DelayWithBackoffAsync(attempt, ct);
                    continue;
                }

                return response;
            }
            catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException) && attempt < _options.MaxRetries)
            {
                lastError = ex;
                _logger.LogWarning(ex, "ConfigVault request failed (attempt {Attempt}/{MaxRetries}); retrying.", attempt + 1, _options.MaxRetries);
                await DelayWithBackoffAsync(attempt, ct);
            }
        }

        throw lastError ?? new HttpRequestException("ConfigVault request failed after retries.");
    }

    private static Task DelayWithBackoffAsync(int attempt, CancellationToken ct)
    {
        var baseMs = 250 * Math.Pow(2, attempt);
        var jitterMs = Random.Shared.Next(0, 150);
        return Task.Delay(TimeSpan.FromMilliseconds(baseMs + jitterMs), ct);
    }

    public void Dispose()
    {
        _tokenLock.Dispose();
        if (_ownsHttpClient)
        {
            _http.Dispose();
        }
    }
}
