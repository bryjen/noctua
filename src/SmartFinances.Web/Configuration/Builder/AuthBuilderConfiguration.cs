using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartFinances.Web.Configuration.App;
using SmartFinances.Web.Configuration.Options;
using SmartFinances.Web.Data;
using SmartFinances.Web.Services.User.Auth;
using SmartFinances.Web.Services.User.Context;

namespace SmartFinances.Web.Configuration.Builder;

public static class AuthBuilderConfiguration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection ConfigureCookieAuthentication(IConfiguration configuration,
            IHostEnvironment environment)
        {
            services.Configure<OAuthSettings>(configuration.GetSection(OAuthSettings.SectionName));

            var oauthSettings = configuration.GetSection(OAuthSettings.SectionName).Get<OAuthSettings>() ?? new OAuthSettings();
            var hasGoogleAuth = !string.IsNullOrWhiteSpace(oauthSettings.Google.ClientId)
                                && !string.IsNullOrWhiteSpace(oauthSettings.Google.ClientSecret);
            var hasMicrosoftAuth = !string.IsNullOrWhiteSpace(oauthSettings.Microsoft.ClientId)
                                   && !string.IsNullOrWhiteSpace(oauthSettings.Microsoft.ClientSecret);

            var authentication = services.AddAuthentication(AuthConstants.CookieScheme)
                .AddCookie(AuthConstants.CookieScheme, options =>
                {
                    options.LoginPath = "/login";
                    options.LogoutPath = "/logout";
                    options.Cookie.Name = "SmartFinances.Auth";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.ExpireTimeSpan = TimeSpan.FromDays(30);
                    options.SlidingExpiration = true;

                    options.Events = new CookieAuthenticationEvents
                    {
                        OnValidatePrincipal = async context =>
                        {
                            var validatedAtStr = context.Principal?.FindFirst("validated_at")?.Value;
                            if (validatedAtStr is null || !long.TryParse(validatedAtStr, out var ticks))
                            {
                                context.RejectPrincipal();
                                await context.HttpContext.SignOutAsync(AuthConstants.CookieScheme);
                                return;
                            }

                            var startupInfo = context.HttpContext.RequestServices.GetRequiredService<AppStartupInfo>();
                            var validatedAt = new DateTime(ticks, DateTimeKind.Utc);
                            if (validatedAt >= startupInfo.StartedAtUtc)
                                return;

                            var userIdStr = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                            if (userIdStr is null || !Guid.TryParse(userIdStr, out var userId))
                            {
                                context.RejectPrincipal();
                                await context.HttpContext.SignOutAsync(AuthConstants.CookieScheme);
                                return;
                            }

                            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                            if (!await db.Users.AnyAsync(u => u.Id == userId))
                            {
                                context.RejectPrincipal();
                                await context.HttpContext.SignOutAsync(AuthConstants.CookieScheme);
                                return;
                            }

                            context.ReplacePrincipal(context.Principal!);
                            context.ShouldRenew = true;
                        }
                    };

                    if (!environment.IsDevelopment())
                    {
                        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    }
                })
                .AddCookie(AuthConstants.ExternalCookieScheme, options =>
                {
                    options.Cookie.Name = "SmartFinances.External";
                    options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
                });

            if (hasGoogleAuth)
            {
                authentication.AddGoogle(AuthConstants.GoogleScheme, options =>
                {
                    options.SignInScheme = AuthConstants.ExternalCookieScheme;
                    options.ClientId = oauthSettings.Google.ClientId;
                    options.ClientSecret = oauthSettings.Google.ClientSecret;
                });
            }

            if (hasMicrosoftAuth)
            {
                authentication.AddMicrosoftAccount(AuthConstants.MicrosoftScheme, options =>
                {
                    options.SignInScheme = AuthConstants.ExternalCookieScheme;
                    options.ClientId = oauthSettings.Microsoft.ClientId;
                    options.ClientSecret = oauthSettings.Microsoft.ClientSecret;
                });
            }

            services.AddAuthorization();
            services.AddHttpContextAccessor();
            services.AddCascadingAuthenticationState();

            return services;
        }

        public IServiceCollection ConfigureUserAuthServices()
        {
            services.AddHttpClient();
            services.AddScoped<PasswordValidator>();
            services.AddScoped<AuthService>();
            services.AddScoped<DemoUserContext>();
            services.AddScoped<AuthUserContext>();
            services.AddScoped<IUserContext>(sp =>
            {
                var mode = sp.GetRequiredService<IOptions<AuthModeOptions>>().Value;
                return mode.IsDemoMode
                    ? sp.GetRequiredService<DemoUserContext>()
                    : sp.GetRequiredService<AuthUserContext>();
            });

            return services;
        }

        public IServiceCollection ConfigureRequestLocalization(CultureInfo culture)
        {
            services.Configure<RequestLocalizationOptions>(options =>
            {
                options.DefaultRequestCulture = new RequestCulture(culture);
                options.SupportedCultures = [culture];
                options.SupportedUICultures = [culture];
            });

            return services;
        }
    }
}
