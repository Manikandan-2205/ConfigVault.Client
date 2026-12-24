namespace ConfigVault.Admin.Models.Settings;

public sealed record SettingVersionDto(
    long SettingValueId,
    int SettingId,
    int Version,
    string? ChangeNote,
    int CreatedByUserId,
    string CreatedByUserName,
    DateTime CreatedAt);
