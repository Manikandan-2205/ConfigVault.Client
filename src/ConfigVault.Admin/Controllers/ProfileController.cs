using ConfigVault.Admin.Models.Auth;
using ConfigVault.Admin.Security;
using ConfigVault.Admin.Services;
using ConfigVault.Admin.ViewModels.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Admin.Controllers;

[Authorize]
public sealed class ProfileController(
    IConfigVaultAdminApi api,
    IOneTimeSecretStore secretStore) : BaseAdminController
{
    private const string MfaSetupTokenKey = "ProfileMfaSetupToken";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var res = await api.GetProfileAsync(ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        if (!res.Success) SetError(res.Message);

        MfaSetupResponse? mfaSetup = null;
        if (TempData[MfaSetupTokenKey] is string token)
        {
            mfaSetup = secretStore.Consume<MfaSetupResponse>(CurrentSessionId, token);
        }

        return View(new ProfileIndexViewModel
        {
            Profile = res.Data,
            MfaSetup = mfaSetup
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartMfa(CancellationToken ct)
    {
        var setup = await api.SetupMfaAsync(ct);
        if (setup.StatusCode == 401) return RedirectToExpired();
        if (!setup.Success || setup.Data is null)
        {
            SetError(setup.Message);
        }
        else
        {
            TempData[MfaSetupTokenKey] = secretStore.Store(CurrentSessionId, setup.Data, TimeSpan.FromMinutes(5));
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmMfa(ConfirmMfaInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index));
        }

        var res = await api.ConfirmMfaAsync(model.Code.Trim(), ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res, "Two-factor authentication (MFA) enabled successfully.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index));
        }

        var res = await api.ChangePasswordAsync(model.CurrentPassword, model.NewPassword, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res, "Password changed successfully.");
        return RedirectToAction(nameof(Index));
    }
}
