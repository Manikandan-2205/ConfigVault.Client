namespace ConfigVault.Admin.Security;

/// <summary>
/// Server-side BFF token store. Real RS256 JWTs remain strictly inside server memory and are
/// NEVER sent to browser cookies, localStorage, or client JavaScript.
/// </summary>
public interface IServerTokenVault
{
    string Store(string accessToken, DateTimeOffset expiresAt, bool isSystemAdmin);
    ServerSessionToken? Get(string? sessionId);
    void Remove(string? sessionId);
}
