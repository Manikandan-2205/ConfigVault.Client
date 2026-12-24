namespace ConfigVault.ClientSdk;

public sealed class ConfigVaultAccessDeniedException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
