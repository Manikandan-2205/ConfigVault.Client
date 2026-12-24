namespace ConfigVault.Admin.Security;

/// <summary>
/// Ephemeral single-use server-side store for PRG display of one-time secrets and audited reveals.
/// Prevents secrets from ever touching cookies/TempData while avoiding POST form resubmission prompts.
/// </summary>
public interface IOneTimeSecretStore
{
    string Store<T>(string? sessionId, T payload, TimeSpan? ttl = null) where T : class;
    T? Consume<T>(string? sessionId, string? token) where T : class;
}
