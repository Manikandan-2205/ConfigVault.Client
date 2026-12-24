using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConfigVault.ClientSdk;
using ConfigVault.ClientSdk.Caching;
using ConfigVault.ClientSdk.Http;
using ConfigVault.ClientSdk.Models;
using Xunit;

namespace ConfigVault.Client.Tests;

public sealed class ClientSdkTests
{
    [Fact]
    public void DpapiConfigCache_SavesLoadsExpiresAndClears()
    {
        if (!OperatingSystem.IsWindows()) return;

        var tempFile = Path.Combine(Path.GetTempPath(), $"cv_test_{Guid.NewGuid():N}.cvcache");
        try
        {
            var cache = new DpapiConfigCache(tempFile);
            cache.Save(new Dictionary<string, string> { ["Smtp:Password"] = "secret-value-123" });

            // Raw file must NOT contain plaintext secret
            var raw = File.ReadAllText(tempFile);
            Assert.DoesNotContain("secret-value-123", raw);

            var loaded = cache.Load(TimeSpan.FromHours(1));
            Assert.NotNull(loaded);
            Assert.Equal("secret-value-123", loaded["Smtp:Password"]);

            // Expired cache returns null
            File.SetLastWriteTimeUtc(tempFile, DateTime.UtcNow.AddHours(-80));
            Assert.Null(cache.Load(TimeSpan.FromHours(72)));

            cache.Clear();
            Assert.False(File.Exists(tempFile));
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task ConfigVaultClient_FallsBackToCacheOnNetworkError_AndWipesOn403()
    {
        var fakeCache = new InMemoryCache();
        fakeCache.Save(new Dictionary<string, string> { ["KeyA"] = "CachedVal" });

        // Network outage -> returns cached values
        using var outageHttp = new HttpClient(new StubHandler((_, _) => throw new HttpRequestException("down")))
        {
            BaseAddress = new Uri("https://vault.local/")
        };
        using var outageClient = new ConfigVaultClient(
            new ConfigVaultClientOptions { BaseUrl = "https://vault.local", ClientId = "c1", ClientSecret = "s1", MaxRetries = 0 },
            outageHttp,
            fakeCache);

        var fallback = await outageClient.LoadAllAsync();
        Assert.Equal("CachedVal", fallback["KeyA"]);

        // Auth rejection (403) -> MUST wipe cache and throw!
        using var denyHttp = new HttpClient(new StubHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden))))
        {
            BaseAddress = new Uri("https://vault.local/")
        };
        using var denyClient = new ConfigVaultClient(
            new ConfigVaultClientOptions { BaseUrl = "https://vault.local", ClientId = "c1", ClientSecret = "s1", MaxRetries = 0 },
            denyHttp,
            fakeCache);

        await Assert.ThrowsAsync<ConfigVaultAccessDeniedException>(() => denyClient.LoadAllAsync());
        Assert.True(fakeCache.WasCleared);
        Assert.Null(fakeCache.Load(TimeSpan.FromHours(72)));
    }

    [Fact]
    public async Task ConfigVaultClient_LogsInAndLoadsValues()
    {
        var fakeCache = new InMemoryCache();
        var handler = new StubHandler((req, _) =>
        {
            if (req.RequestUri!.AbsolutePath.EndsWith("/auth/token", StringComparison.Ordinal))
            {
                var body = new ApiResponse<TokenResponse>
                {
                    Success = true,
                    StatusCode = 200,
                    Data = new TokenResponse("jwt-123", "Bearer", DateTimeOffset.UtcNow.AddMinutes(15), "Client", "app1")
                };
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(body)
                });
            }

            Assert.Equal("Bearer", req.Headers.Authorization?.Scheme);
            Assert.Equal("jwt-123", req.Headers.Authorization?.Parameter);

            var cfg = new ApiResponse<List<ConfigValueDto>>
            {
                Success = true,
                StatusCode = 200,
                Data = [new ConfigValueDto("Db:Timeout", "30", "int", 1)]
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(cfg)
            });
        });

        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://vault.local/") };
        using var client = new ConfigVaultClient(
            new ConfigVaultClientOptions { BaseUrl = "https://vault.local", ClientId = "app1", ClientSecret = "sec" },
            http,
            fakeCache);

        var values = await client.LoadAllAsync();
        Assert.Equal("30", values["Db:Timeout"]);
        Assert.Equal("30", fakeCache.Load(TimeSpan.FromHours(1))?["Db:Timeout"]);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> fn) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            fn(request, cancellationToken);
    }

    private sealed class InMemoryCache : IConfigCache
    {
        private Dictionary<string, string>? _data;
        public bool WasCleared { get; private set; }
        public void Save(IReadOnlyDictionary<string, string> values) => _data = new(values);
        public Dictionary<string, string>? Load(TimeSpan maxAge) => _data is null ? null : new(_data);
        public void Clear() { _data = null; WasCleared = true; }
    }
}
