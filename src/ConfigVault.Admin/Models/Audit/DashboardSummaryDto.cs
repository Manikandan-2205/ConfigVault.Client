namespace ConfigVault.Admin.Models.Audit;

public sealed record DashboardSummaryDto(
    int ApplicationCount,
    int ActiveSettingCount,
    int ActiveApiClientCount,
    int ActiveUserCount,
    int ActiveGroupCount,
    int FailedEventsLast24Hours,
    IReadOnlyList<AuditLogDto> RecentAudits);
