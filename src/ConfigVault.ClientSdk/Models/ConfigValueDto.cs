namespace ConfigVault.ClientSdk.Models;

public sealed record ConfigValueDto(
    string Key,
    string Value,
    string ValueType,
    int Version);
