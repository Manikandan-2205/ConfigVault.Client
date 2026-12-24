using ConfigVault.Admin.Models.Settings;
using ConfigVault.Admin.Security;
using ConfigVault.Admin.Services;
using ConfigVault.Admin.ViewModels.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Admin.Controllers;

[Authorize]
public sealed class SettingsController(
    IConfigVaultAdminApi api,
    IOneTimeSecretStore secretStore) : BaseAdminController
{
    private const string RevealTokenKey = "SettingsRevealToken";

    [HttpGet]
    public async Task<IActionResult> Index(
        int? applicationId,
        int? environmentId,
        string? search,
        bool includeInactive = false,
        int? historyId = null,
        CancellationToken ct = default)
    {
        SettingRevealDto? revealed = null;
        if (TempData[RevealTokenKey] is string token)
        {
            revealed = secretStore.Consume<SettingRevealDto>(CurrentSessionId, token);
        }

        var vm = await BuildViewModelAsync(applicationId, environmentId, search, includeInactive, revealed, historyId, ct);
        if (vm is null) return RedirectToExpired();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateSettingInputModel model,
        int? filterAppId,
        int? filterEnvId,
        string? filterSearch,
        bool includeInactive,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index), new { applicationId = filterAppId, environmentId = filterEnvId, search = filterSearch, includeInactive });
        }

        var res = await api.CreateSettingAsync(new
        {
            model.ApplicationId,
            model.EnvironmentId,
            model.KeyName,
            model.Value,
            model.Description,
            model.ValueType,
            model.IsSecret,
            model.IsClientVisible,
            model.ChangeNote
        }, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res);
        return RedirectToAction(nameof(Index), new { applicationId = model.ApplicationId, environmentId = model.EnvironmentId, search = filterSearch, includeInactive });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditSettingInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index), new { applicationId = model.FilterAppId, environmentId = model.FilterEnvId, search = model.FilterSearch, includeInactive = model.IncludeInactive });
        }

        var res = await api.UpdateSettingAsync(model.Id, new
        {
            value = string.IsNullOrEmpty(model.Value) ? null : model.Value,
            model.Description,
            model.ValueType,
            model.IsSecret,
            model.IsClientVisible,
            model.IsActive,
            model.ChangeNote
        }, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res);
        return RedirectToAction(nameof(Index), new { applicationId = model.FilterAppId, environmentId = model.FilterEnvId, search = model.FilterSearch, includeInactive = model.IncludeInactive });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reveal(
        int id,
        int? filterAppId,
        int? filterEnvId,
        string? filterSearch,
        bool includeInactive,
        CancellationToken ct)
    {
        var reveal = await api.RevealSettingAsync(id, ct: ct);
        if (reveal.StatusCode == 401) return RedirectToExpired();
        if (!reveal.Success || reveal.Data is null)
        {
            SetError(reveal.Message);
        }
        else
        {
            TempData[RevealTokenKey] = secretStore.Store(CurrentSessionId, reveal.Data);
        }

        return RedirectToAction(nameof(Index), new { applicationId = filterAppId, environmentId = filterEnvId, search = filterSearch, includeInactive });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rollback(
        int id,
        int targetVersion,
        int? filterAppId,
        int? filterEnvId,
        string? filterSearch,
        bool includeInactive,
        CancellationToken ct)
    {
        var res = await api.RollbackSettingAsync(id, targetVersion, $"Rollback to v{targetVersion}", ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res, $"Rolled back to v{targetVersion} (created new v{res.Data?.CurrentVersion}).");
        return RedirectToAction(nameof(Index), new { applicationId = filterAppId, environmentId = filterEnvId, search = filterSearch, includeInactive });
    }

    private async Task<SettingsIndexViewModel?> BuildViewModelAsync(
        int? appId,
        int? envId,
        string? search,
        bool includeInactive,
        SettingRevealDto? revealed,
        int? historyId,
        CancellationToken ct)
    {
        var appsTask = api.GetApplicationsAsync(ct);
        var envsTask = api.GetEnvironmentsAsync(ct);
        var settingsTask = api.GetSettingsAsync(appId, envId, search, includeInactive, ct);
        await Task.WhenAll(appsTask, envsTask, settingsTask);

        if (appsTask.Result.StatusCode == 401 || envsTask.Result.StatusCode == 401 || settingsTask.Result.StatusCode == 401)
            return null;

        if (!settingsTask.Result.Success) SetError(settingsTask.Result.Message);

        var settings = settingsTask.Result.Data ?? [];
        SettingSummaryDto? historyTarget = null;
        List<SettingVersionDto> history = [];
        if (historyId.HasValue)
        {
            historyTarget = settings.FirstOrDefault(s => s.SettingId == historyId.Value);
            var histRes = await api.GetSettingHistoryAsync(historyId.Value, ct);
            if (histRes.Success) history = histRes.Data ?? [];
            else SetError(histRes.Message);
        }

        return new SettingsIndexViewModel
        {
            Applications = appsTask.Result.Data ?? [],
            Environments = envsTask.Result.Data ?? [],
            Settings = settings,
            FilterAppId = appId,
            FilterEnvId = envId,
            FilterSearch = search,
            IncludeInactive = includeInactive,
            Revealed = revealed,
            HistoryTarget = historyTarget,
            History = history
        };
    }
}
