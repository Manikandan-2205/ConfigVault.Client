using ConfigVault.Admin.Models.ApiClients;
using ConfigVault.Admin.Models.Applications;

namespace ConfigVault.Admin.ViewModels.ApiClients;

public sealed class ApiClientsIndexViewModel
{
    public IReadOnlyList<ApiClientDto> Clients { get; init; } = [];
    public IReadOnlyList<ApplicationDto> Applications { get; init; } = [];
    public IReadOnlyList<EnvironmentDto> Environments { get; init; } = [];
    public string? OneTimeClientId { get; init; }
    public string? OneTimeSecret { get; init; }
}
