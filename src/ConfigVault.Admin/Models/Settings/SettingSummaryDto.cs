namespace ConfigVault.Admin.Models.Settings;

public sealed record SettingSummaryDto(
    int SettingId,
    int ApplicationId,
    string ApplicationCode,
    int EnvironmentId,
    string EnvironmentName,
    string KeyName,
    string? Description,
    string ValueType,
    bool IsSecret,
    bool IsClientVisible,
    int CurrentVersion,
    bool IsActive,
    DateTime UpdatedAt,
    string DisplayValue);
