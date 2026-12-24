using ConfigVault.Admin.Models.Applications;
using ConfigVault.Admin.Models.Settings;

namespace ConfigVault.Admin.ViewModels.Settings;

public sealed class SettingsIndexViewModel
{
    public IReadOnlyList<ApplicationDto> Applications { get; init; } = [];
    public IReadOnlyList<EnvironmentDto> Environments { get; init; } = [];
    public IReadOnlyList<SettingSummaryDto> Settings { get; init; } = [];
    public int? FilterAppId { get; init; }
    public int? FilterEnvId { get; init; }
    public string? FilterSearch { get; init; }
    public bool IncludeInactive { get; init; }
    public SettingRevealDto? Revealed { get; init; }
    public SettingSummaryDto? HistoryTarget { get; init; }
    public IReadOnlyList<SettingVersionDto> History { get; init; } = [];
}
