namespace ConfigVault.Admin.Models.Groups;

public sealed record GroupMemberDto(int UserId, string UserName, string DisplayName, bool IsActive);
