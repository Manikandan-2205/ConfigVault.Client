using System.Security.Claims;
using ConfigVault.Admin.Models.Auth;
using ConfigVault.Admin.Security;
using ConfigVault.Admin.Services;
using ConfigVault.Admin.ViewModels.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Admin.Controllers;

[AllowAnonymous]
public sealed class AccountController(
    IConfigVaultAdminApi api,
    IServerTokenVault vault,
    IDataProtectionProvider dp,
    IWebHostEnvironment env) : Controller
{
    private const string MfaCookieName = "ConfigVault.Admin.MfaChallenge";
    private const string MfaReturnUrlCookieName = "ConfigVault.Admin.ReturnUrl";
    private const string MfaProtectorPurpose = "ConfigVault.Admin.MfaChallenge.v1";

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToSafeLocalUrl(returnUrl);
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await api.LoginAsync(model.UserName.Trim(), model.Password, ct);
        if (!result.Success || result.Data is null)
        {
            ViewData["Error"] = result.Message;
            return View(model);
        }

        if (result.Data.MfaRequired && !string.IsNullOrEmpty(result.Data.ChallengeToken))
        {
            var protectedToken = dp.CreateProtector(MfaProtectorPurpose).Protect(result.Data.ChallengeToken);
            var cookieOpts = new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Secure = !env.IsDevelopment(),
                Expires = DateTimeOffset.UtcNow.AddMinutes(5)
            };
            Response.Cookies.Append(MfaCookieName, protectedToken, cookieOpts);
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                Response.Cookies.Append(MfaReturnUrlCookieName, model.ReturnUrl, cookieOpts);
            }

            return RedirectToAction(nameof(MfaVerify));
        }

        if (result.Data.Token is null)
        {
            ViewData["Error"] = "Login did not return an access token.";
            return View(model);
        }

        await SignInServerSessionAsync(result.Data.Token);
        return RedirectToSafeLocalUrl(model.ReturnUrl);
    }

    [HttpGet]
    public IActionResult MfaVerify()
    {
        if (!Request.Cookies.ContainsKey(MfaCookieName))
        {
            TempData["Error"] = "Please sign in with your username and password first.";
            return RedirectToAction(nameof(Login));
        }

        return View(new MfaVerifyViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MfaVerify(MfaVerifyViewModel model, CancellationToken ct)
    {
        if (!Request.Cookies.TryGetValue(MfaCookieName, out var protectedChallenge))
        {
            TempData["Error"] = "MFA session expired. Please sign in again.";
            return RedirectToAction(nameof(Login));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string challengeToken;
        try
        {
            challengeToken = dp.CreateProtector(MfaProtectorPurpose).Unprotect(protectedChallenge);
        }
        catch
        {
            Response.Cookies.Delete(MfaCookieName);
            Response.Cookies.Delete(MfaReturnUrlCookieName);
            TempData["Error"] = "Invalid MFA session. Please sign in again.";
            return RedirectToAction(nameof(Login));
        }

        var result = await api.VerifyMfaAsync(challengeToken, model.Code.Trim(), ct);
        if (!result.Success || result.Data is null)
        {
            ViewData["Error"] = result.Message;
            return View(model);
        }

        var returnUrl = Request.Cookies[MfaReturnUrlCookieName];
        Response.Cookies.Delete(MfaCookieName);
        Response.Cookies.Delete(MfaReturnUrlCookieName);
        await SignInServerSessionAsync(result.Data);
        return RedirectToSafeLocalUrl(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        vault.Remove(User.FindFirstValue(AdminClaimTypes.SessionId));
        Response.Cookies.Delete(MfaCookieName);
        Response.Cookies.Delete(MfaReturnUrlCookieName);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public async Task<IActionResult> Expired()
    {
        vault.Remove(User.FindFirstValue(AdminClaimTypes.SessionId));
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Error"] = "Your session expired. Please sign in again.";
        return RedirectToAction(nameof(Login));
    }

    private IActionResult RedirectToSafeLocalUrl(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");

    private async Task SignInServerSessionAsync(TokenResponse token)
    {
        var sid = vault.Store(token.AccessToken, token.ExpiresAt, token.IsSystemAdmin);
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, token.Subject),
            new(AdminClaimTypes.SessionId, sid),
            new(AdminClaimTypes.IsSystemAdmin, token.IsSystemAdmin ? "true" : "false")
        };
        if (token.IsSystemAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, "SystemAdmin"));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = false, ExpiresUtc = token.ExpiresAt });
    }
}
