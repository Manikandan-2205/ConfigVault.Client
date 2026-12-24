namespace ConfigVault.Admin.Models.Auth;

public sealed record MfaSetupResponse(string ManualEntryKey, string OtpAuthUri);
