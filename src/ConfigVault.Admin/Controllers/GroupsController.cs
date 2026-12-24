using ConfigVault.Admin.Extensions;
using ConfigVault.Admin.Models.Groups;
using ConfigVault.Admin.Services;
using ConfigVault.Admin.ViewModels.Groups;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Admin.Controllers;

[Authorize(Policy = ServiceCollectionExtensions.SystemAdminOnlyPolicy)]
public sealed class GroupsController(IConfigVaultAdminApi api) : BaseAdminController
{
    [HttpGet]
    public async Task<IActionResult> Index(int? selectedId = null, CancellationToken ct = default)
    {
        var groupsTask = api.GetGroupsAsync(ct);
        var usersTask = api.GetUsersAsync(ct);
        var appsTask = api.GetApplicationsAsync(ct);
        var envsTask = api.GetEnvironmentsAsync(ct);
        await Task.WhenAll(groupsTask, usersTask, appsTask, envsTask);

        if (groupsTask.Result.StatusCode == 401) return RedirectToExpired();
        if (!groupsTask.Result.Success) SetError(groupsTask.Result.Message);

        var groups = groupsTask.Result.Data ?? [];
        GroupDetailDto? selected = null;
        var targetId = selectedId ?? groups.FirstOrDefault()?.GroupId;
        if (targetId.HasValue)
        {
            var detailRes = await api.GetGroupDetailAsync(targetId.Value, ct);
            if (detailRes.Success) selected = detailRes.Data;
        }

        return View(new GroupsIndexViewModel
        {
            Groups = groups,
            Selected = selected,
            Users = usersTask.Result.Data ?? [],
            Applications = appsTask.Result.Data ?? [],
            Environments = envsTask.Result.Data ?? []
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateGroupInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index));
        }

        var res = await api.CreateGroupAsync(model.Name, model.Description, model.IsSystemAdmin, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        if (res.Success)
        {
            SetSuccess("Group created.");
            return RedirectToAction(nameof(Index), new { selectedId = res.Data?.GroupId });
        }

        SetError(res.Message);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditGroupInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index), new { selectedId = model.Id });
        }

        var res = await api.UpdateGroupAsync(model.Id, model.Name, model.Description, model.IsSystemAdmin, model.IsActive, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res, "Group updated.");
        return RedirectToAction(nameof(Index), new { selectedId = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMember(int groupId, int userId, CancellationToken ct)
    {
        if (userId > 0)
        {
            var res = await api.AddGroupMemberAsync(groupId, userId, ct);
            if (res.StatusCode == 401) return RedirectToExpired();
            ApplyApiOutcome(res, "Member added.");
        }

        return RedirectToAction(nameof(Index), new { selectedId = groupId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMember(int groupId, int userId, CancellationToken ct)
    {
        var res = await api.RemoveGroupMemberAsync(groupId, userId, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res, "Member removed.");
        return RedirectToAction(nameof(Index), new { selectedId = groupId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAccess(SetGroupAccessInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            SetModelStateError();
            return RedirectToAction(nameof(Index), new { selectedId = model.GroupId });
        }

        var res = await api.SetGroupAccessAsync(model.GroupId, model.ApplicationId, model.EnvironmentId, model.Role, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res, "Access rule saved.");
        return RedirectToAction(nameof(Index), new { selectedId = model.GroupId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAccess(int groupId, int applicationId, int environmentId, CancellationToken ct)
    {
        var res = await api.RemoveGroupAccessAsync(groupId, applicationId, environmentId, ct);
        if (res.StatusCode == 401) return RedirectToExpired();
        ApplyApiOutcome(res, "Access rule removed.");
        return RedirectToAction(nameof(Index), new { selectedId = groupId });
    }
}
