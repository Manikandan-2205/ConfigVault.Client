namespace ConfigVault.Admin.Models.Groups;

public sealed record GroupAccessDto(
    int GroupId,
    int ApplicationId,
    string ApplicationCode,
    int EnvironmentId,
    string EnvironmentName,
    string Role);
