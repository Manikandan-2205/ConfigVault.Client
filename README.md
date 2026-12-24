# ConfigVault.Client

ASP.NET Core MVC Admin UI (`.cshtml` + Tailwind CSS v4) and reusable .NET 10 Client SDK for **ConfigVault**.

## Projects

- `src/ConfigVault.Admin` — **ASP.NET Core MVC (.NET 10)** Admin Portal organized into `Controllers/`, `ViewModels/`, `Models/`, `Services/`, `Options/`, `Extensions/`, `Middleware/`, `Security/`, and `Views/`:
  - Strongly-typed ViewModels and DataAnnotations input models with Razor Tag Helpers (`asp-for`, `asp-validation-for`)
  - **Tailwind CSS v4** (`Styles/input.css` compiled to `wwwroot/css/app.css`) + responsive shell, accessible modals/drawers, and focus-ring styles (`wwwroot/css/site.css`)
  - Zero inline JavaScript (strict CSP), accessible custom confirmation dialog, mobile sidebar drawer, and password visibility toggles (`wwwroot/js/theme.js`)
  - **Backend-for-Frontend (BFF)** auth model (`IServerTokenVault` + `IOneTimeSecretStore` for PRG one-time secret/reveal display) where RS256 JWTs and revealed secrets never leave server memory to browser cookies
- `src/ConfigVault.ClientSdk` — Reusable .NET 10 configuration client library with JWT caching, retry with backoff + jitter, Windows DPAPI encrypted local fallback (72h), automatic cache wipe on `401`/`403`, and `IConfiguration` integration.
- `tests/ConfigVault.Client.Tests` — Unit tests for DPAPI caching, fail-closed `403` handling, BFF token vault, and single-use secret store.

## Common UI Theme (Tailwind CSS v4)

All theme tokens and reusable component classes live in:

- [src/ConfigVault.Admin/Styles/input.css](src/ConfigVault.Admin/Styles/input.css) — `@theme` palette (`--color-brand-*`, `--color-sidebar`, `--color-canvas`, `--color-surface`, `--color-line`) and reusable `cv-*` component classes (`cv-card`, `cv-btn-*`, `cv-input`, `cv-select`, `cv-table`, `cv-badge-*`, `cv-alert-*`, `cv-drawer`, `cv-secret-box`).
- [src/ConfigVault.Admin/wwwroot/css/site.css](src/ConfigVault.Admin/wwwroot/css/site.css) — responsive mobile shell, accessible confirmation dialog, validation states, and password toggle styles.
- Shared layout and partials live in `src/ConfigVault.Admin/Views/Shared/` (`_Layout.cshtml`, `_AuthLayout.cshtml`, `_Alerts.cshtml`, `Error.cshtml`).
- CSP-safe interactive script: `src/ConfigVault.Admin/wwwroot/js/theme.js`.

If you edit `Styles/input.css` or add new Tailwind utility classes in `.cshtml` views, rebuild CSS with the standalone Tailwind v4 CLI (no Node.js required):

```powershell
cd src/ConfigVault.Admin
tailwindcss -i Styles/input.css -o wwwroot/css/app.css --minify
```

## Run Admin UI Locally

Ensure `ConfigVault.Api` is running on `https://localhost:7100`, then:

```powershell
dotnet run --project src/ConfigVault.Admin/ConfigVault.Admin.csproj
```

Open `https://localhost:7200` and sign in with the bootstrap admin credentials from `%LOCALAPPDATA%\ConfigVault\dev-admin-credentials.txt`.

## Use `ConfigVault.ClientSdk` in Your Apps

```csharp
using ConfigVault.ClientSdk.Configuration;

builder.Configuration.AddConfigVault(options =>
{
    options.BaseUrl = "https://configvault.internal";
    options.ClientId = "billing-web-prod";
    options.ClientSecret = Environment.GetEnvironmentVariable("CONFIGVAULT_CLIENT_SECRET");
    options.CacheMaxAge = TimeSpan.FromHours(72);
    options.RefreshInterval = TimeSpan.FromMinutes(5);
});
```

For Windows desktop apps (returns only `IsClientVisible = true` settings):

```csharp
builder.Configuration.AddConfigVault(options =>
{
    options.BaseUrl = "https://configvault.internal";
    options.UseWindowsAuth = true;
    options.ApplicationCode = "StockDesktop";
    options.EnvironmentName = "Prod";
});
```

## Run Tests

```powershell
dotnet test ConfigVault.Client.sln
```
