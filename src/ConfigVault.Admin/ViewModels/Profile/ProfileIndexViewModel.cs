using ConfigVault.Admin.Models.Auth;

namespace ConfigVault.Admin.ViewModels.Profile;

public sealed class ProfileIndexViewModel
{
    public CurrentProfileDto? Profile { get; init; }
    public MfaSetupResponse? MfaSetup { get; init; }
}
