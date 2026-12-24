using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;
using SmartFinances.Configuration.Options;
using SmartFinances.Data;
using SmartFinances.Models;
using SmartFinances.Models.Identity;
using SmartFinances.Services.Email;
using SmartFinances.Services.User.Auth;
using SmartFinances.Services.User.Context;
using SmartFinances.Services.User.Jwt;
using SmartFinances.Services.User;
using Resend;

namespace SmartFinances.Web.Configuration.Builder;

public static class AuthBuilderConfiguration
{
    public static IServiceCollection ConfigureCookieAuthentication(this IServiceCollection services, IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.Configure<OAuthSettings>(configuration.GetSection(OAuthSettings.SectionName));
        services.Configure<LocalAuthOptions>(configuration.GetSection(LocalAuthOptions.SectionName));

        var oauthSettings = configuration.GetSection(OAuthSettings.SectionName).Get<OAuthSettings>() ?? new OAuthSettings();
        var localAuthOptions = configuration.GetSection(LocalAuthOptions.SectionName).Get<LocalAuthOptions>() ?? new LocalAuthOptions();
        var hasGoogleAuth = !string.IsNullOrWhiteSpace(oauthSettings.Google.ClientId)
                            && !string.IsNullOrWhiteSpace(oauthSettings.Google.ClientSecret);
        var hasMicrosoftAuth = !string.IsNullOrWhiteSpace(oauthSettings.Microsoft.ClientId)
                               && !string.IsNullOrWhiteSpace(oauthSettings.Microsoft.ClientSecret);

        services.AddIdentity<User, IdentityRole<Guid>>(options =>
        {
            // Password settings. Match our previous PasswordValidator where possible.
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequireUppercase = true;
            options.Password.RequiredLength = 12;
            options.Password.RequiredUniqueChars = 1;

            // Lockout settings.
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;

            // User settings.
            options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
            options.User.RequireUniqueEmail = true;
            
            options.SignIn.RequireConfirmedEmail = localAuthOptions.RequireEmailConfirmationForSignIn;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/login";
            options.LogoutPath = "/api/auth/logout";
            options.AccessDeniedPath = "/access-denied";
            options.Cookie.Name = "SmartFinances.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromDays(30);
            options.SlidingExpiration = true;

            if (!environment.IsDevelopment())
            {
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            }
        });

        var authentication = services.AddAuthentication();

        if (hasGoogleAuth)
        {
            authentication.AddGoogle(AuthConstants.GoogleScheme, options =>
            {
                options.SignInScheme = IdentityConstants.ExternalScheme;
                options.ClientId = oauthSettings.Google.ClientId;
                options.ClientSecret = oauthSettings.Google.ClientSecret;
                options.ClaimActions.MapJsonKey("picture", "picture");
            });
        }

        if (hasMicrosoftAuth)
        {
            authentication.AddMicrosoftAccount(AuthConstants.MicrosoftScheme, options =>
            {
                options.SignInScheme = IdentityConstants.ExternalScheme;
                options.ClientId = oauthSettings.Microsoft.ClientId;
                options.ClientSecret = oauthSettings.Microsoft.ClientSecret;
                options.ClaimActions.MapJsonKey("picture", "picture");
            });
        }

        services.AddAuthorization();
        services.AddHttpContextAccessor();
        services.AddCascadingAuthenticationState();

        return services;
    }

    public static IServiceCollection ConfigureUserAuthServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient();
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

        services.Configure<LocalAuthOptions>(configuration.GetSection(LocalAuthOptions.SectionName));
        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));

        var resendApiKey = configuration["Email:Resend:ApiKey"] ?? string.Empty;
        services.AddSingleton<IResend>(ResendClient.Create(resendApiKey));

        services.AddScoped<EmailService>();
        services.AddScoped<PasswordResetService>();

        // JWT services
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.AddScoped<JwtTokenService>();
        services.AddScoped<RefreshTokenService>();

        return services;
    }

    public static IServiceCollection ConfigureRequestLocalization(this IServiceCollection services, CultureInfo culture)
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


