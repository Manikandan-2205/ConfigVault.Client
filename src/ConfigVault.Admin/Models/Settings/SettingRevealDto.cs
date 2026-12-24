namespace ConfigVault.Admin.Models.Settings;

public sealed record SettingRevealDto(
    int SettingId,
    string KeyName,
    string Value,
    int Version,
    bool IsSecret);
