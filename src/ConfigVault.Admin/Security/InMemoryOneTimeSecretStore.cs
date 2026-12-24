using System.Collections.Concurrent;

namespace ConfigVault.Admin.Security;

public sealed class InMemoryOneTimeSecretStore : IOneTimeSecretStore
{
    private sealed record Entry(string SessionId, object Payload, DateTimeOffset ExpiresAt);

    private static readonly TimeSpan DefaultTtl = TimeSpan.FromSeconds(60);
    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    public string Store<T>(string? sessionId, T payload, TimeSpan? ttl = null) where T : class
    {
        PruneExpired();
        var token = Guid.NewGuid().ToString("N");
        var expiresAt = DateTimeOffset.UtcNow.Add(ttl ?? DefaultTtl);
        _entries[token] = new Entry(sessionId ?? string.Empty, payload, expiresAt);
        return token;
    }

    public T? Consume<T>(string? sessionId, string? token) where T : class
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(sessionId))
        {
            return null;
        }

        if (!_entries.TryGetValue(token, out var entry))
        {
            return null;
        }

        if (!string.Equals(entry.SessionId, sessionId, StringComparison.Ordinal))
        {
            return null;
        }

        if (!_entries.TryRemove(token, out var removed) || removed.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return null;
        }

        return removed.Payload as T;
    }

    private void PruneExpired()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var kv in _entries)
        {
            if (kv.Value.ExpiresAt <= now)
            {
                _entries.TryRemove(kv.Key, out _);
            }
        }
    }
}
