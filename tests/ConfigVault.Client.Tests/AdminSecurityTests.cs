using ConfigVault.Admin.Security;
using Xunit;

namespace ConfigVault.Client.Tests;

public sealed class AdminSecurityTests
{
    [Fact]
    public void InMemoryServerTokenVault_StoresGetsExpiresAndRemoves()
    {
        var vault = new InMemoryServerTokenVault();
        var sid = vault.Store("jwt-abc", DateTimeOffset.UtcNow.AddMinutes(10), isSystemAdmin: true);

        var active = vault.Get(sid);
        Assert.NotNull(active);
        Assert.Equal("jwt-abc", active.AccessToken);
        Assert.True(active.IsSystemAdmin);

        vault.Remove(sid);
        Assert.Null(vault.Get(sid));

        var expiredSid = vault.Store("jwt-expired", DateTimeOffset.UtcNow.AddSeconds(-1), isSystemAdmin: false);
        Assert.Null(vault.Get(expiredSid));
    }

    [Fact]
    public void InMemoryOneTimeSecretStore_IsSingleUseAndSessionBound()
    {
        var store = new InMemoryOneTimeSecretStore();
        var token = store.Store("session-1", "one-time-secret-value");

        // Wrong session cannot consume
        Assert.Null(store.Consume<string>("session-2", token));

        // First read by owning session succeeds, second read returns null (PRG single-use)
        Assert.Equal("one-time-secret-value", store.Consume<string>("session-1", token));
        Assert.Null(store.Consume<string>("session-1", token));

        // Expired token returns null
        var expiredToken = store.Store("session-1", "expired", TimeSpan.FromMilliseconds(-1));
        Assert.Null(store.Consume<string>("session-1", expiredToken));
    }
}
