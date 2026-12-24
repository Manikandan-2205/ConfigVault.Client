namespace ConfigVault.Admin.Models.Auth;

public sealed record AdminLoginResponse(bool MfaRequired, string? ChallengeToken, TokenResponse? Token);
