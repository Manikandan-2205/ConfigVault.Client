namespace ConfigVault.Admin.Security;

public sealed record ServerSessionToken(string AccessToken, DateTimeOffset ExpiresAt, bool IsSystemAdmin);
