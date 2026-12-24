using ConfigVault.Admin.Models.Groups;
using ConfigVault.Admin.Models.Users;

namespace ConfigVault.Admin.ViewModels.Users;

public sealed class UsersIndexViewModel
{
    public IReadOnlyList<UserDto> Users { get; init; } = [];
    public IReadOnlyList<GroupDto> Groups { get; init; } = [];
}
