namespace ConfigVault.Admin.Models.Auth;

public sealed record TokenResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    string ActorType,
    string Subject,
    string? ApplicationCode,
    string? EnvironmentName,
    bool IsSystemAdmin,
    bool MfaEnabled);
