using ConfigVault.Admin.Extensions;
using ConfigVault.Admin.Services;
using ConfigVault.Admin.ViewModels.Applications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Admin.Controllers;

[Authorize]
public sealed class ApplicationsController(IConfigVaultAdminApi api) : BaseAdminController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var res = await api.GetApplicationsAsync(ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        if (!res.Success) SetError(res.Message);
        return View(new ApplicationsIndexViewModel { Applications = res.Data ?? [] });
    }

    [HttpPost]
    [Authorize(Policy = ServiceCollectionExtensions.SystemAdminOnlyPolicy)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateApplicationInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index));
        }

        var res = await api.CreateApplicationAsync(model.Code, model.Name, model.Description, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = ServiceCollectionExtensions.SystemAdminOnlyPolicy)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditApplicationInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index));
        }

        var res = await api.UpdateApplicationAsync(model.Id, model.Name, model.Description, model.IsActive, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = ServiceCollectionExtensions.SystemAdminOnlyPolicy)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RotateKey(int id, CancellationToken ct)
    {
        var res = await api.RotateApplicationKeyAsync(id, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res, $"Data key rotated to v{res.Data?.ActiveKeyVersion}. Previous versions remain decryptable.");
        return RedirectToAction(nameof(Index));
    }
}
