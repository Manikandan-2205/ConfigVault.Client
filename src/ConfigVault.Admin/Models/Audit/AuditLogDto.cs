namespace ConfigVault.Admin.Models.Audit;

public sealed record AuditLogDto(
    long AuditId,
    DateTime OccurredAt,
    string ActorType,
    string ActorName,
    string Action,
    int? ApplicationId,
    string? ApplicationCode,
    int? EnvironmentId,
    string? EnvironmentName,
    string? Target,
    string? Details,
    string? IpAddress,
    string? CorrelationId,
    bool Success);
