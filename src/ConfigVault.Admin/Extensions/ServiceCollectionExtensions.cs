using System.Security.Claims;
using ConfigVault.Admin.Options;
using ConfigVault.Admin.Security;
using ConfigVault.Admin.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;

namespace ConfigVault.Admin.Extensions;

public static class ServiceCollectionExtensions
{
    public const string SystemAdminOnlyPolicy = "SystemAdminOnly";

    public static IServiceCollection AddConfigVaultAdminServices(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment)
    {
        services.AddOptions<ConfigVaultApiOptions>()
            .Bind(configuration.GetSection(ConfigVaultApiOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpContextAccessor();
        services.AddDataProtection();
        services.AddSingleton<IServerTokenVault, InMemoryServerTokenVault>();
        services.AddSingleton<IOneTimeSecretStore, InMemoryOneTimeSecretStore>();

        // Backend-for-Frontend (BFF): browser cookie holds ONLY opaque claims + session ID.
        // The real RS256 JWT never leaves the Admin server process.
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "ConfigVault.Admin.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = isDevelopment
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/Login";
                options.ExpireTimeSpan = TimeSpan.FromMinutes(15);
                options.SlidingExpiration = false;

                options.Events = new CookieAuthenticationEvents
                {
                    OnValidatePrincipal = context =>
                    {
                        var vault = context.HttpContext.RequestServices.GetRequiredService<IServerTokenVault>();
                        var sid = context.Principal?.FindFirstValue(AdminClaimTypes.SessionId);
                        if (vault.Get(sid) is null)
                        {
                            context.RejectPrincipal();
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(SystemAdminOnlyPolicy, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim(AdminClaimTypes.IsSystemAdmin, "true"));

        services.AddHttpClient<IConfigVaultAdminApi, ConfigVaultAdminApi>((sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<ConfigVaultApiOptions>>().Value;
            client.BaseAddress = new Uri(opts.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
        });

        return services;
    }
}
