using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using ConfigVault.Admin.Models.ApiClients;
using ConfigVault.Admin.Models.Applications;
using ConfigVault.Admin.Models.Audit;
using ConfigVault.Admin.Models.Auth;
using ConfigVault.Admin.Models.Common;
using ConfigVault.Admin.Models.Groups;
using ConfigVault.Admin.Models.Settings;
using ConfigVault.Admin.Models.Users;
using ConfigVault.Admin.Security;

namespace ConfigVault.Admin.Services;

/// <summary>
/// Typed HTTP client used by MVC controllers to talk to ConfigVault.Api.
/// Reads the current user's server-side JWT from IServerTokenVault via IHttpContextAccessor.
/// </summary>
public sealed class ConfigVaultAdminApi(
    HttpClient http,
    IHttpContextAccessor httpContextAccessor,
    IServerTokenVault tokenVault,
    ILogger<ConfigVaultAdminApi> logger) : IConfigVaultAdminApi
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // Auth (anonymous)
    public Task<ApiResponse<AdminLoginResponse>> LoginAsync(string userName, string password, CancellationToken ct = default) =>
        SendAnonymousAsync<AdminLoginResponse>(HttpMethod.Post, "api/v1/auth/admin/login", new { userName, password }, ct);

    public Task<ApiResponse<TokenResponse>> VerifyMfaAsync(string challengeToken, string code, CancellationToken ct = default) =>
        SendAnonymousAsync<TokenResponse>(HttpMethod.Post, "api/v1/auth/admin/mfa/verify", new { challengeToken, code }, ct);

    // Profile & MFA (admin cannot self-disable MFA; only System Admin can reset it)
    public Task<ApiResponse<CurrentProfileDto>> GetProfileAsync(CancellationToken ct = default) =>
        SendAsync<CurrentProfileDto>(HttpMethod.Get, "api/v1/auth/profile", ct: ct);

    public Task<ApiResponse<MfaSetupResponse>> SetupMfaAsync(CancellationToken ct = default) =>
        SendAsync<MfaSetupResponse>(HttpMethod.Post, "api/v1/auth/admin/mfa/setup", ct: ct);

    public Task<ApiResponse> ConfirmMfaAsync(string code, CancellationToken ct = default) =>
        SendNoDataAsync(HttpMethod.Post, "api/v1/auth/admin/mfa/confirm", new { code }, ct);

    public Task<ApiResponse> ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken ct = default) =>
        SendNoDataAsync(HttpMethod.Post, "api/v1/auth/admin/change-password", new { currentPassword, newPassword }, ct);

    // Dashboard & Audit
    public Task<ApiResponse<DashboardSummaryDto>> GetDashboardAsync(CancellationToken ct = default) =>
        SendAsync<DashboardSummaryDto>(HttpMethod.Get, "api/v1/admin/dashboard", ct: ct);

    public Task<ApiResponse<PagedResult<AuditLogDto>>> QueryAuditAsync(
        string? actorName, string? action, int? applicationId, bool? success, int page = 1, int pageSize = 25, CancellationToken ct = default)
    {
        var qs = new List<string> { $"page={page}", $"pageSize={pageSize}" };
        if (!string.IsNullOrWhiteSpace(actorName)) qs.Add($"actorName={Uri.EscapeDataString(actorName.Trim())}");
        if (!string.IsNullOrWhiteSpace(action)) qs.Add($"action={Uri.EscapeDataString(action.Trim())}");
        if (applicationId.HasValue) qs.Add($"applicationId={applicationId.Value}");
        if (success.HasValue) qs.Add($"success={success.Value.ToString().ToLowerInvariant()}");
        return SendAsync<PagedResult<AuditLogDto>>(HttpMethod.Get, $"api/v1/admin/audit?{string.Join("&", qs)}", ct: ct);
    }

    // Applications & Environments
    public Task<ApiResponse<List<ApplicationDto>>> GetApplicationsAsync(CancellationToken ct = default) =>
        SendAsync<List<ApplicationDto>>(HttpMethod.Get, "api/v1/admin/applications", ct: ct);

    public Task<ApiResponse<List<EnvironmentDto>>> GetEnvironmentsAsync(CancellationToken ct = default) =>
        SendAsync<List<EnvironmentDto>>(HttpMethod.Get, "api/v1/admin/environments", ct: ct);

    public Task<ApiResponse<ApplicationDto>> CreateApplicationAsync(string code, string name, string? description, CancellationToken ct = default) =>
        SendAsync<ApplicationDto>(HttpMethod.Post, "api/v1/admin/applications", new { code, name, description }, ct);

    public Task<ApiResponse<ApplicationDto>> UpdateApplicationAsync(int id, string name, string? description, bool isActive, CancellationToken ct = default) =>
        SendAsync<ApplicationDto>(HttpMethod.Put, $"api/v1/admin/applications/{id}", new { name, description, isActive }, ct);

    public Task<ApiResponse<ApplicationDto>> RotateApplicationKeyAsync(int id, CancellationToken ct = default) =>
        SendAsync<ApplicationDto>(HttpMethod.Post, $"api/v1/admin/applications/{id}/rotate-key", ct: ct);

    // Settings
    public Task<ApiResponse<List<SettingSummaryDto>>> GetSettingsAsync(
        int? applicationId, int? environmentId, string? search, bool includeInactive, CancellationToken ct = default)
    {
        var qs = new List<string> { $"includeInactive={includeInactive.ToString().ToLowerInvariant()}" };
        if (applicationId.HasValue) qs.Add($"applicationId={applicationId.Value}");
        if (environmentId.HasValue) qs.Add($"environmentId={environmentId.Value}");
        if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search.Trim())}");
        return SendAsync<List<SettingSummaryDto>>(HttpMethod.Get, $"api/v1/admin/settings?{string.Join("&", qs)}", ct: ct);
    }

    public Task<ApiResponse<SettingSummaryDto>> CreateSettingAsync(object body, CancellationToken ct = default) =>
        SendAsync<SettingSummaryDto>(HttpMethod.Post, "api/v1/admin/settings", body, ct);

    public Task<ApiResponse<SettingSummaryDto>> UpdateSettingAsync(int id, object body, CancellationToken ct = default) =>
        SendAsync<SettingSummaryDto>(HttpMethod.Put, $"api/v1/admin/settings/{id}", body, ct);

    public Task<ApiResponse<SettingRevealDto>> RevealSettingAsync(int id, int? version = null, CancellationToken ct = default) =>
        SendAsync<SettingRevealDto>(HttpMethod.Post,
            version.HasValue ? $"api/v1/admin/settings/{id}/reveal?version={version.Value}" : $"api/v1/admin/settings/{id}/reveal",
            ct: ct);

    public Task<ApiResponse<List<SettingVersionDto>>> GetSettingHistoryAsync(int id, CancellationToken ct = default) =>
        SendAsync<List<SettingVersionDto>>(HttpMethod.Get, $"api/v1/admin/settings/{id}/history", ct: ct);

    public Task<ApiResponse<SettingSummaryDto>> RollbackSettingAsync(int id, int targetVersion, string? changeNote, CancellationToken ct = default) =>
        SendAsync<SettingSummaryDto>(HttpMethod.Post, $"api/v1/admin/settings/{id}/rollback", new { targetVersion, changeNote }, ct);

    // API Clients
    public Task<ApiResponse<List<ApiClientDto>>> GetApiClientsAsync(CancellationToken ct = default) =>
        SendAsync<List<ApiClientDto>>(HttpMethod.Get, "api/v1/admin/clients", ct: ct);

    public Task<ApiResponse<ApiClientCreatedDto>> CreateApiClientAsync(object body, CancellationToken ct = default) =>
        SendAsync<ApiClientCreatedDto>(HttpMethod.Post, "api/v1/admin/clients", body, ct);

    public Task<ApiResponse<ApiClientDto>> UpdateApiClientAsync(int id, object body, CancellationToken ct = default) =>
        SendAsync<ApiClientDto>(HttpMethod.Put, $"api/v1/admin/clients/{id}", body, ct);

    public Task<ApiResponse<ApiClientCreatedDto>> RotateClientSecretAsync(int id, CancellationToken ct = default) =>
        SendAsync<ApiClientCreatedDto>(HttpMethod.Post, $"api/v1/admin/clients/{id}/rotate-secret", ct: ct);

    // Users
    public Task<ApiResponse<List<UserDto>>> GetUsersAsync(CancellationToken ct = default) =>
        SendAsync<List<UserDto>>(HttpMethod.Get, "api/v1/admin/users", ct: ct);

    public Task<ApiResponse<UserDto>> CreateUserAsync(object body, CancellationToken ct = default) =>
        SendAsync<UserDto>(HttpMethod.Post, "api/v1/admin/users", body, ct);

    public Task<ApiResponse<UserDto>> UpdateUserAsync(int id, object body, CancellationToken ct = default) =>
        SendAsync<UserDto>(HttpMethod.Put, $"api/v1/admin/users/{id}", body, ct);

    public Task<ApiResponse> UnlockUserAsync(int id, CancellationToken ct = default) =>
        SendNoDataAsync(HttpMethod.Post, $"api/v1/admin/users/{id}/unlock", ct: ct);

    public Task<ApiResponse> ResetUserPasswordAsync(int id, string newPassword, CancellationToken ct = default) =>
        SendNoDataAsync(HttpMethod.Post, $"api/v1/admin/users/{id}/reset-password", new { newPassword }, ct);

    public Task<ApiResponse> ResetUserMfaAsync(int id, CancellationToken ct = default) =>
        SendNoDataAsync(HttpMethod.Post, $"api/v1/admin/users/{id}/reset-mfa", ct: ct);

    // Groups & Access
    public Task<ApiResponse<List<GroupDto>>> GetGroupsAsync(CancellationToken ct = default) =>
        SendAsync<List<GroupDto>>(HttpMethod.Get, "api/v1/admin/groups", ct: ct);

    public Task<ApiResponse<GroupDetailDto>> GetGroupDetailAsync(int id, CancellationToken ct = default) =>
        SendAsync<GroupDetailDto>(HttpMethod.Get, $"api/v1/admin/groups/{id}", ct: ct);

    public Task<ApiResponse<GroupDto>> CreateGroupAsync(string name, string? description, bool isSystemAdmin, CancellationToken ct = default) =>
        SendAsync<GroupDto>(HttpMethod.Post, "api/v1/admin/groups", new { name, description, isSystemAdmin }, ct);

    public Task<ApiResponse<GroupDto>> UpdateGroupAsync(int id, string name, string? description, bool isSystemAdmin, bool isActive, CancellationToken ct = default) =>
        SendAsync<GroupDto>(HttpMethod.Put, $"api/v1/admin/groups/{id}", new { name, description, isSystemAdmin, isActive }, ct);

    public Task<ApiResponse> AddGroupMemberAsync(int groupId, int userId, CancellationToken ct = default) =>
        SendNoDataAsync(HttpMethod.Post, $"api/v1/admin/groups/{groupId}/members", new { userId }, ct);

    public Task<ApiResponse> RemoveGroupMemberAsync(int groupId, int userId, CancellationToken ct = default) =>
        SendNoDataAsync(HttpMethod.Delete, $"api/v1/admin/groups/{groupId}/members/{userId}", ct: ct);

    public Task<ApiResponse<GroupAccessDto>> SetGroupAccessAsync(int groupId, int applicationId, int environmentId, string role, CancellationToken ct = default) =>
        SendAsync<GroupAccessDto>(HttpMethod.Put, $"api/v1/admin/groups/{groupId}/access", new { applicationId, environmentId, role }, ct);

    public Task<ApiResponse> RemoveGroupAccessAsync(int groupId, int applicationId, int environmentId, CancellationToken ct = default) =>
        SendNoDataAsync(HttpMethod.Delete, $"api/v1/admin/groups/{groupId}/access/{applicationId}/{environmentId}", ct: ct);

    private ServerSessionToken? GetToken()
    {
        var sid = httpContextAccessor.HttpContext?.User.FindFirstValue(AdminClaimTypes.SessionId);
        return tokenVault.Get(sid);
    }

    private async Task<ApiResponse<T>> SendAnonymousAsync<T>(HttpMethod method, string url, object? body, CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(method, url);
            if (body is not null) req.Content = JsonContent.Create(body, options: JsonOptions);
            using var resp = await http.SendAsync(req, ct);
            return await ReadEnvelopeAsync<T>(resp, ct);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "API connectivity failure on {Method} {Url}", method, url);
            return new ApiResponse<T> { Success = false, StatusCode = 503, Message = $"Cannot reach ConfigVault API: {ex.Message}" };
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "API request timed out on {Method} {Url}", method, url);
            return new ApiResponse<T> { Success = false, StatusCode = 504, Message = "ConfigVault API request timed out." };
        }
    }

    private async Task<ApiResponse<T>> SendAsync<T>(HttpMethod method, string url, object? body = null, CancellationToken ct = default)
    {
        var token = GetToken();
        if (token is null)
        {
            return new ApiResponse<T> { Success = false, StatusCode = 401, Message = "Your session has expired. Please sign in again." };
        }

        try
        {
            using var req = new HttpRequestMessage(method, url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
            if (body is not null) req.Content = JsonContent.Create(body, options: JsonOptions);
            using var resp = await http.SendAsync(req, ct);
            return await ReadEnvelopeAsync<T>(resp, ct);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "API connectivity failure on {Method} {Url}", method, url);
            return new ApiResponse<T> { Success = false, StatusCode = 503, Message = $"Cannot reach ConfigVault API: {ex.Message}" };
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "API request timed out on {Method} {Url}", method, url);
            return new ApiResponse<T> { Success = false, StatusCode = 504, Message = "ConfigVault API request timed out." };
        }
    }

    private async Task<ApiResponse> SendNoDataAsync(HttpMethod method, string url, object? body = null, CancellationToken ct = default)
    {
        var token = GetToken();
        if (token is null)
        {
            return new ApiResponse { Success = false, StatusCode = 401, Message = "Your session has expired. Please sign in again." };
        }

        try
        {
            using var req = new HttpRequestMessage(method, url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
            if (body is not null) req.Content = JsonContent.Create(body, options: JsonOptions);
            using var resp = await http.SendAsync(req, ct);
            var parsed = await resp.Content.ReadFromJsonAsync<ApiResponse>(JsonOptions, ct);
            return parsed ?? new ApiResponse { Success = resp.IsSuccessStatusCode, StatusCode = (int)resp.StatusCode, Message = resp.ReasonPhrase ?? "Completed." };
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            logger.LogError(ex, "API failure on {Method} {Url}", method, url);
            return new ApiResponse { Success = false, StatusCode = 503, Message = $"Cannot reach ConfigVault API: {ex.Message}" };
        }
    }

    private async Task<ApiResponse<T>> ReadEnvelopeAsync<T>(HttpResponseMessage resp, CancellationToken ct)
    {
        try
        {
            var parsed = await resp.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonOptions, ct);
            if (parsed is not null)
            {
                if (!parsed.Success && parsed.StatusCode >= 500)
                {
                    logger.LogError("API returned {StatusCode} ({TraceId}): {Message}", parsed.StatusCode, parsed.TraceId, parsed.Message);
                }
                return parsed;
            }
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Failed to deserialize API JSON response (HTTP {StatusCode})", (int)resp.StatusCode);
        }

        return new ApiResponse<T>
        {
            Success = resp.IsSuccessStatusCode,
            StatusCode = (int)resp.StatusCode,
            Message = resp.StatusCode == HttpStatusCode.Unauthorized
                ? "Your session has expired. Please sign in again."
                : resp.ReasonPhrase ?? "Unexpected response from API."
        };
    }
}
