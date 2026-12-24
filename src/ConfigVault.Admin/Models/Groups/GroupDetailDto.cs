namespace ConfigVault.Admin.Models.Groups;

public sealed record GroupDetailDto(
    int GroupId,
    string Name,
    string? Description,
    bool IsSystemAdmin,
    bool IsActive,
    DateTime CreatedAt,
    IReadOnlyList<GroupMemberDto> Members,
    IReadOnlyList<GroupAccessDto> AccessRules);
