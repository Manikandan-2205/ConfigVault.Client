using ConfigVault.Admin.Models.ApiClients;
using ConfigVault.Admin.Models.Applications;
using ConfigVault.Admin.Models.Audit;
using ConfigVault.Admin.Models.Auth;
using ConfigVault.Admin.Models.Common;
using ConfigVault.Admin.Models.Groups;
using ConfigVault.Admin.Models.Settings;
using ConfigVault.Admin.Models.Users;

namespace ConfigVault.Admin.Services;

public interface IConfigVaultAdminApi
{
    // Auth
    Task<ApiResponse<AdminLoginResponse>> LoginAsync(string userName, string password, CancellationToken ct = default);
    Task<ApiResponse<TokenResponse>> VerifyMfaAsync(string challengeToken, string code, CancellationToken ct = default);
    Task<ApiResponse<CurrentProfileDto>> GetProfileAsync(CancellationToken ct = default);
    Task<ApiResponse<MfaSetupResponse>> SetupMfaAsync(CancellationToken ct = default);
    Task<ApiResponse> ConfirmMfaAsync(string code, CancellationToken ct = default);
    Task<ApiResponse> ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken ct = default);

    // Dashboard & Audit
    Task<ApiResponse<DashboardSummaryDto>> GetDashboardAsync(CancellationToken ct = default);
    Task<ApiResponse<PagedResult<AuditLogDto>>> QueryAuditAsync(
        string? actorName,
        string? action,
        int? applicationId,
        bool? success,
        int page = 1,
        int pageSize = 25,
        CancellationToken ct = default);

    // Applications & Environments
    Task<ApiResponse<List<ApplicationDto>>> GetApplicationsAsync(CancellationToken ct = default);
    Task<ApiResponse<List<EnvironmentDto>>> GetEnvironmentsAsync(CancellationToken ct = default);
    Task<ApiResponse<ApplicationDto>> CreateApplicationAsync(string code, string name, string? description, CancellationToken ct = default);
    Task<ApiResponse<ApplicationDto>> UpdateApplicationAsync(int id, string name, string? description, bool isActive, CancellationToken ct = default);
    Task<ApiResponse<ApplicationDto>> RotateApplicationKeyAsync(int id, CancellationToken ct = default);

    // Settings
    Task<ApiResponse<List<SettingSummaryDto>>> GetSettingsAsync(
        int? applicationId,
        int? environmentId,
        string? search,
        bool includeInactive,
        CancellationToken ct = default);
    Task<ApiResponse<SettingSummaryDto>> CreateSettingAsync(object body, CancellationToken ct = default);
    Task<ApiResponse<SettingSummaryDto>> UpdateSettingAsync(int id, object body, CancellationToken ct = default);
    Task<ApiResponse<SettingRevealDto>> RevealSettingAsync(int id, int? version = null, CancellationToken ct = default);
    Task<ApiResponse<List<SettingVersionDto>>> GetSettingHistoryAsync(int id, CancellationToken ct = default);
    Task<ApiResponse<SettingSummaryDto>> RollbackSettingAsync(int id, int targetVersion, string? changeNote, CancellationToken ct = default);

    // API Clients
    Task<ApiResponse<List<ApiClientDto>>> GetApiClientsAsync(CancellationToken ct = default);
    Task<ApiResponse<ApiClientCreatedDto>> CreateApiClientAsync(object body, CancellationToken ct = default);
    Task<ApiResponse<ApiClientDto>> UpdateApiClientAsync(int id, object body, CancellationToken ct = default);
    Task<ApiResponse<ApiClientCreatedDto>> RotateClientSecretAsync(int id, CancellationToken ct = default);

    // Users
    Task<ApiResponse<List<UserDto>>> GetUsersAsync(CancellationToken ct = default);
    Task<ApiResponse<UserDto>> CreateUserAsync(object body, CancellationToken ct = default);
    Task<ApiResponse<UserDto>> UpdateUserAsync(int id, object body, CancellationToken ct = default);
    Task<ApiResponse> UnlockUserAsync(int id, CancellationToken ct = default);
    Task<ApiResponse> ResetUserPasswordAsync(int id, string newPassword, CancellationToken ct = default);
    Task<ApiResponse> ResetUserMfaAsync(int id, CancellationToken ct = default);

    // Groups & Access
    Task<ApiResponse<List<GroupDto>>> GetGroupsAsync(CancellationToken ct = default);
    Task<ApiResponse<GroupDetailDto>> GetGroupDetailAsync(int id, CancellationToken ct = default);
    Task<ApiResponse<GroupDto>> CreateGroupAsync(string name, string? description, bool isSystemAdmin, CancellationToken ct = default);
    Task<ApiResponse<GroupDto>> UpdateGroupAsync(int id, string name, string? description, bool isSystemAdmin, bool isActive, CancellationToken ct = default);
    Task<ApiResponse> AddGroupMemberAsync(int groupId, int userId, CancellationToken ct = default);
    Task<ApiResponse> RemoveGroupMemberAsync(int groupId, int userId, CancellationToken ct = default);
    Task<ApiResponse<GroupAccessDto>> SetGroupAccessAsync(int groupId, int applicationId, int environmentId, string role, CancellationToken ct = default);
    Task<ApiResponse> RemoveGroupAccessAsync(int groupId, int applicationId, int environmentId, CancellationToken ct = default);
}
