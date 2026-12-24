using ConfigVault.Admin.Models.Applications;
using ConfigVault.Admin.Models.Groups;
using ConfigVault.Admin.Models.Users;

namespace ConfigVault.Admin.ViewModels.Groups;

public sealed class GroupsIndexViewModel
{
    public IReadOnlyList<GroupDto> Groups { get; init; } = [];
    public GroupDetailDto? Selected { get; init; }
    public IReadOnlyList<UserDto> Users { get; init; } = [];
    public IReadOnlyList<ApplicationDto> Applications { get; init; } = [];
    public IReadOnlyList<EnvironmentDto> Environments { get; init; } = [];
}
