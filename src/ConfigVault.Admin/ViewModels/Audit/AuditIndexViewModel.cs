using ConfigVault.Admin.Models.Applications;
using ConfigVault.Admin.Models.Audit;
using ConfigVault.Admin.Models.Common;

namespace ConfigVault.Admin.ViewModels.Audit;

public sealed class AuditIndexViewModel
{
    public IReadOnlyList<ApplicationDto> Applications { get; init; } = [];
    public PagedResult<AuditLogDto>? Logs { get; init; }
    public string? Actor { get; init; }
    public string? ActionName { get; init; }
    public int? ApplicationId { get; init; }
    public bool? Success { get; init; }
    public int PageSize { get; init; } = 25;
}
