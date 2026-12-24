using ConfigVault.Admin.Extensions;
using ConfigVault.Admin.Services;
using ConfigVault.Admin.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Admin.Controllers;

[Authorize(Policy = ServiceCollectionExtensions.SystemAdminOnlyPolicy)]
public sealed class UsersController(IConfigVaultAdminApi api) : BaseAdminController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var usersTask = api.GetUsersAsync(ct);
        var groupsTask = api.GetGroupsAsync(ct);
        await Task.WhenAll(usersTask, groupsTask);

        if (usersTask.Result.StatusCode == 401) return RedirectToExpired();
        if (!usersTask.Result.Success) SetError(usersTask.Result.Message);

        return View(new UsersIndexViewModel
        {
            Users = usersTask.Result.Data ?? [],
            Groups = groupsTask.Result.Data ?? []
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index));
        }

        var res = await api.CreateUserAsync(new
        {
            model.UserName,
            model.DisplayName,
            model.Email,
            password = string.IsNullOrWhiteSpace(model.Password) ? null : model.Password,
            windowsSid = string.IsNullOrWhiteSpace(model.WindowsSid) ? null : model.WindowsSid,
            groupIds = model.GroupIds ?? []
        }, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditUserInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index));
        }

        var res = await api.UpdateUserAsync(model.Id, new
        {
            model.DisplayName,
            model.Email,
            windowsSid = string.IsNullOrWhiteSpace(model.WindowsSid) ? null : model.WindowsSid,
            model.IsActive,
            groupIds = model.GroupIds ?? []
        }, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unlock(int id, CancellationToken ct)
    {
        var res = await api.UnlockUserAsync(id, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res, "User unlocked.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index));
        }

        var res = await api.ResetUserPasswordAsync(model.Id, model.NewPassword, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res, "Password reset successfully.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetMfa(int id, CancellationToken ct)
    {
        var res = await api.ResetUserMfaAsync(id, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res, "MFA reset for user.");
        return RedirectToAction(nameof(Index));
    }
}
