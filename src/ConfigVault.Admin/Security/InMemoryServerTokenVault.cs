using System.Collections.Concurrent;

namespace ConfigVault.Admin.Security;

public sealed class InMemoryServerTokenVault : IServerTokenVault
{
    private readonly ConcurrentDictionary<string, ServerSessionToken> _tokens = new(StringComparer.Ordinal);

    public string Store(string accessToken, DateTimeOffset expiresAt, bool isSystemAdmin)
    {
        PruneExpired();
        var sessionId = Guid.NewGuid().ToString("N");
        _tokens[sessionId] = new ServerSessionToken(accessToken, expiresAt, isSystemAdmin);
        return sessionId;
    }

    public ServerSessionToken? Get(string? sessionId)
    {
        if (string.IsNullOrEmpty(sessionId))
        {
            return null;
        }

        if (!_tokens.TryGetValue(sessionId, out var entry))
        {
            return null;
        }

        if (entry.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _tokens.TryRemove(sessionId, out _);
            return null;
        }

        return entry;
    }

    public void Remove(string? sessionId)
    {
        if (!string.IsNullOrEmpty(sessionId))
        {
            _tokens.TryRemove(sessionId, out _);
        }
    }

    private void PruneExpired()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var kv in _tokens)
        {
            if (kv.Value.ExpiresAt <= now)
            {
                _tokens.TryRemove(kv.Key, out _);
            }
        }
    }
}
