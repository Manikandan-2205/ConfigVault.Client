using ConfigVault.Admin.Extensions;
using ConfigVault.Admin.Security;
using ConfigVault.Admin.Services;
using ConfigVault.Admin.ViewModels.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Admin.Controllers;

[Authorize(Policy = ServiceCollectionExtensions.SystemAdminOnlyPolicy)]
public sealed class ApiClientsController(
    IConfigVaultAdminApi api,
    IOneTimeSecretStore secretStore) : BaseAdminController
{
    private const string OneTimeSecretTokenKey = "ApiClientSecretToken";

    private sealed record OneTimeSecretDisplay(string ClientId, string Secret);

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        OneTimeSecretDisplay? oneTime = null;
        if (TempData[OneTimeSecretTokenKey] is string token)
        {
            oneTime = secretStore.Consume<OneTimeSecretDisplay>(CurrentSessionId, token);
        }

        var vm = await BuildViewModelAsync(oneTime?.ClientId, oneTime?.Secret, ct);
        if (vm is null) return RedirectToExpired();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateApiClientInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index));
        }

        var res = await api.CreateApiClientAsync(new
        {
            model.ClientId,
            model.Name,
            model.ApplicationId,
            model.EnvironmentId,
            model.GenerateSecret,
            certThumbprint = string.IsNullOrWhiteSpace(model.CertThumbprint) ? null : model.CertThumbprint,
            allowedIps = string.IsNullOrWhiteSpace(model.AllowedIps) ? null : model.AllowedIps,
            model.ExpiresAt
        }, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        if (!res.Success || res.Data is null)
        {
            SetError(res.Message);
            return RedirectToAction(nameof(Index));
        }

        if (!string.IsNullOrEmpty(res.Data.ClientSecret))
        {
            TempData[OneTimeSecretTokenKey] = secretStore.Store(
                CurrentSessionId,
                new OneTimeSecretDisplay(res.Data.Client.ClientId, res.Data.ClientSecret));
        }
        else
        {
            SetSuccess("API client created.");
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditApiClientInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index));
        }

        var res = await api.UpdateApiClientAsync(model.Id, new
        {
            model.Name,
            certThumbprint = string.IsNullOrWhiteSpace(model.CertThumbprint) ? null : model.CertThumbprint,
            allowedIps = string.IsNullOrWhiteSpace(model.AllowedIps) ? null : model.AllowedIps,
            model.ExpiresAt,
            model.IsActive
        }, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RotateSecret(int id, CancellationToken ct)
    {
        var res = await api.RotateClientSecretAsync(id, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        if (!res.Success || res.Data is null)
        {
            SetError(res.Message);
        }
        else if (!string.IsNullOrEmpty(res.Data.ClientSecret))
        {
            TempData[OneTimeSecretTokenKey] = secretStore.Store(
                CurrentSessionId,
                new OneTimeSecretDisplay(res.Data.Client.ClientId, res.Data.ClientSecret));
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<ApiClientsIndexViewModel?> BuildViewModelAsync(string? secretClientId, string? oneTimeSecret, CancellationToken ct)
    {
        var clientsTask = api.GetApiClientsAsync(ct);
        var appsTask = api.GetApplicationsAsync(ct);
        var envsTask = api.GetEnvironmentsAsync(ct);
        await Task.WhenAll(clientsTask, appsTask, envsTask);

        if (clientsTask.Result.StatusCode == 401) return null;
        if (!clientsTask.Result.Success) SetError(clientsTask.Result.Message);

        return new ApiClientsIndexViewModel
        {
            Clients = clientsTask.Result.Data ?? [],
            Applications = appsTask.Result.Data ?? [],
            Environments = envsTask.Result.Data ?? [],
            OneTimeClientId = secretClientId,
            OneTimeSecret = oneTimeSecret
        };
    }
}
