using ConfigVault.Admin.Models.Applications;

namespace ConfigVault.Admin.ViewModels.Applications;

public sealed class ApplicationsIndexViewModel
{
    public IReadOnlyList<ApplicationDto> Applications { get; init; } = [];
}
