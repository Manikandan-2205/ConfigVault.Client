using ConfigVault.Admin.Services;
using ConfigVault.Admin.ViewModels.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Admin.Controllers;

[Authorize]
public sealed class HomeController(IConfigVaultAdminApi api) : BaseAdminController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var res = await api.GetDashboardAsync(ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        if (!res.Success) SetError(res.Message);
        return View(res.Data);
    }

    [AllowAnonymous]
    public IActionResult Error(string? traceId = null) =>
        View(new ErrorViewModel
        {
            TraceId = traceId ?? System.Diagnostics.Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier
        });
}
