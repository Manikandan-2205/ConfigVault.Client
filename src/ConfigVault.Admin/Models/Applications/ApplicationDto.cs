namespace ConfigVault.Admin.Models.Applications;

public sealed record ApplicationDto(
    int ApplicationId,
    string Code,
    string Name,
    string? Description,
    bool IsActive,
    int ActiveKeyVersion,
    string ActiveCertThumbprint,
    DateTime CreatedAt,
    DateTime UpdatedAt);
