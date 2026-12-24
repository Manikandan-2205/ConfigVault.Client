using ConfigVault.Admin.Extensions;
using ConfigVault.Admin.Services;
using ConfigVault.Admin.ViewModels.Audit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Admin.Controllers;

[Authorize(Policy = ServiceCollectionExtensions.SystemAdminOnlyPolicy)]
public sealed class AuditController(IConfigVaultAdminApi api) : BaseAdminController
{
    [HttpGet]
    public async Task<IActionResult> Index(
        string? actor,
        string? actionName,
        int? applicationId,
        bool? success,
        int page = 1,
        int pageSize = 25,
        CancellationToken ct = default)
    {
        var safePageSize = pageSize is 25 or 50 or 100 ? pageSize : 25;
        var appsTask = api.GetApplicationsAsync(ct);
        var logsTask = api.QueryAuditAsync(actor, actionName, applicationId, success, page, safePageSize, ct);
        await Task.WhenAll(appsTask, logsTask);

        if (logsTask.Result.StatusCode == 401) return RedirectToExpired();
        if (!logsTask.Result.Success) SetError(logsTask.Result.Message);

        return View(new AuditIndexViewModel
        {
            Applications = appsTask.Result.Data ?? [],
            Logs = logsTask.Result.Data,
            Actor = actor,
            ActionName = actionName,
            ApplicationId = applicationId,
            Success = success,
            PageSize = safePageSize
        });
    }
}
