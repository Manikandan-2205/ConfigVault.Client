using System.Security.Claims;
using ConfigVault.Admin.Models.Common;
using ConfigVault.Admin.Security;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Admin.Controllers;

public abstract class BaseAdminController : Controller
{
    protected string? CurrentSessionId => User.FindFirstValue(AdminClaimTypes.SessionId);

    protected void SetSuccess(string message) => TempData["Success"] = message;
    protected void SetError(string message) => TempData["Error"] = message;

    protected void SetModelStateError(string fallbackMessage = "Please check the highlighted input fields.")
    {
        var entries = ModelState
            .Where(kv => kv.Value is { Errors.Count: > 0 })
            .SelectMany(kv => kv.Value!.Errors.Select(e => new
            {
                Field = kv.Key,
                Message = string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage
            }))
            .ToList();

        if (entries.Count > 0)
        {
            var logger = HttpContext.RequestServices.GetService<ILoggerFactory>()?.CreateLogger(GetType());
            logger?.LogWarning("ModelState validation failed on {Path}: {Errors}",
                HttpContext.Request.Path.Value,
                string.Join("; ", entries.Select(e => $"{e.Field}={e.Message}")));

            var first = entries[0];
            SetError(string.IsNullOrWhiteSpace(first.Field)
                ? first.Message
                : $"{first.Field}: {first.Message}");
            return;
        }

        SetError(fallbackMessage);
    }

    protected void ApplyApiOutcome(ApiResponse response, string? successOverride = null)
    {
        if (response.Success)
        {
            SetSuccess(successOverride ?? response.Message);
        }
        else
        {
            SetError(response.Message);
        }
    }

    protected void ApplyApiOutcome<T>(ApiResponse<T> response, string? successOverride = null)
    {
        if (response.Success)
        {
            SetSuccess(successOverride ?? response.Message);
        }
        else
        {
            SetError(response.Message);
        }
    }

    protected IActionResult RedirectToExpired() => RedirectToAction("Expired", "Account");
}
