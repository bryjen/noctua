using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using SmartFinances.Web.Configuration.Options;
using SmartFinances.Web.Models.User;
using SmartFinances.Web.Services.User.Auth;

namespace SmartFinances.Web.Configuration.App;

[SuppressMessage("ReSharper", "ClassNeverInstantiated.Local")]
[SuppressMessage("ReSharper", "ArrangeTypeMemberModifiers")]
public static class AuthEndpointsConfiguration
{
    public static WebApplication ConfigureAuthEndpoints(this WebApplication app)
    {
        var oauthSettings = app.Configuration.GetSection(OAuthSettings.SectionName).Get<OAuthSettings>() ?? new OAuthSettings();
        var hasGoogleAuth = !string.IsNullOrWhiteSpace(oauthSettings.Google.ClientId)
                            && !string.IsNullOrWhiteSpace(oauthSettings.Google.ClientSecret);
        var hasMicrosoftAuth = !string.IsNullOrWhiteSpace(oauthSettings.Microsoft.ClientId)
                               && !string.IsNullOrWhiteSpace(oauthSettings.Microsoft.ClientSecret);

        app.MapPost("/login", async (HttpContext httpContext, AuthService authService, [FromForm] LoginForm request) =>
        {
            var redirectPath = GetRedirectPath(request.ReturnUrl);
            var result = await authService.LoginAsync(request.Email ?? string.Empty, request.Password ?? string.Empty);

            if (!result.Success || result.User == null)
            {
                return Results.LocalRedirect($"/login?error=invalid_credentials&returnUrl={Uri.EscapeDataString(redirectPath)}");
            }

            var principal = BuildAppPrincipal(result.User);
            await httpContext.SignInAsync(AuthConstants.CookieScheme, principal);
            return Results.LocalRedirect(redirectPath);
        }).AllowAnonymous().DisableAntiforgery();

        app.MapPost("/register", async (HttpContext httpContext, AuthService authService, [FromForm] RegisterForm request) =>
        {
            var redirectPath = GetRedirectPath(request.ReturnUrl);

            if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
            {
                return Results.LocalRedirect($"/register?error=missing_name&returnUrl={Uri.EscapeDataString(redirectPath)}");
            }

            if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
            {
                return Results.LocalRedirect($"/register?error=password_mismatch&returnUrl={Uri.EscapeDataString(redirectPath)}");
            }

            var result = await authService.RegisterAsync(
                request.Email ?? string.Empty,
                request.Password ?? string.Empty,
                request.FirstName,
                request.LastName);

            if (!result.Success || result.User == null)
            {
                var errorMessage = Uri.EscapeDataString(result.ErrorMessage ?? "Unable to create account");
                return Results.LocalRedirect($"/register?error={errorMessage}&returnUrl={Uri.EscapeDataString(redirectPath)}");
            }

            var principal = BuildAppPrincipal(result.User);
            await httpContext.SignInAsync(AuthConstants.CookieScheme, principal);
            return Results.LocalRedirect(redirectPath);
        }).AllowAnonymous().DisableAntiforgery();

        app.MapGet("/auth/external-login", (string provider, string? returnUrl) =>
        {
            var redirectPath = GetRedirectPath(returnUrl);

            var scheme = provider.Equals("google", StringComparison.OrdinalIgnoreCase) ? AuthConstants.GoogleScheme
                : provider.Equals("microsoft", StringComparison.OrdinalIgnoreCase) ? AuthConstants.MicrosoftScheme
                : null;

            if (scheme is null)
            {
                return Results.BadRequest("Unknown provider.");
            }

            if ((scheme == AuthConstants.GoogleScheme && !hasGoogleAuth)
                || (scheme == AuthConstants.MicrosoftScheme && !hasMicrosoftAuth))
            {
                return Results.BadRequest("Provider is not configured.");
            }

            var properties = new AuthenticationProperties
            {
                RedirectUri = $"/auth/external-callback?returnUrl={Uri.EscapeDataString(redirectPath)}"
            };

            properties.Items["provider"] = scheme;

            return Results.Challenge(properties, [scheme]);
        }).AllowAnonymous();

        app.MapGet("/auth/external-callback", async (HttpContext httpContext, AuthService authService, string? returnUrl) =>
        {
            var redirectPath = GetRedirectPath(returnUrl);

            var externalAuthResult = await httpContext.AuthenticateAsync(AuthConstants.ExternalCookieScheme);
            if (!externalAuthResult.Succeeded || externalAuthResult.Principal is null)
            {
                return Results.LocalRedirect($"/login?error=external_auth_failed&returnUrl={Uri.EscapeDataString(redirectPath)}");
            }

            var provider = externalAuthResult.Properties?.Items is { } items
                           && items.TryGetValue("provider", out var externalProvider)
                ? externalProvider
                : null;
            var authProvider = string.Equals(provider, AuthConstants.GoogleScheme, StringComparison.OrdinalIgnoreCase)
                ? AuthProvider.Google
                : AuthProvider.Microsoft;

            var externalPrincipal = externalAuthResult.Principal;
            var providerUserId = externalPrincipal.FindFirstValue(ClaimTypes.NameIdentifier)
                                 ?? externalPrincipal.FindFirstValue("sub")
                                 ?? externalPrincipal.FindFirstValue("oid");
            var email = externalPrincipal.FindFirstValue(ClaimTypes.Email)
                        ?? externalPrincipal.FindFirstValue("email");
            var firstName = externalPrincipal.FindFirstValue(ClaimTypes.GivenName)
                            ?? externalPrincipal.FindFirstValue("given_name");
            var lastName = externalPrincipal.FindFirstValue(ClaimTypes.Surname)
                           ?? externalPrincipal.FindFirstValue("family_name");

            if (string.IsNullOrWhiteSpace(providerUserId) || string.IsNullOrWhiteSpace(email))
            {
                await httpContext.SignOutAsync(AuthConstants.ExternalCookieScheme);
                return Results.LocalRedirect($"/login?error=external_auth_failed&returnUrl={Uri.EscapeDataString(redirectPath)}");
            }

            var appUserResult = await authService.FindOrCreateExternalUserAsync(authProvider, providerUserId, email, firstName, lastName);
            if (!appUserResult.Success || appUserResult.User is null)
            {
                await httpContext.SignOutAsync(AuthConstants.ExternalCookieScheme);
                return Results.LocalRedirect($"/login?error=external_auth_failed&returnUrl={Uri.EscapeDataString(redirectPath)}");
            }

            var appPrincipal = BuildAppPrincipal(appUserResult.User);
            await httpContext.SignInAsync(AuthConstants.CookieScheme, appPrincipal);
            await httpContext.SignOutAsync(AuthConstants.ExternalCookieScheme);

            return Results.LocalRedirect(redirectPath);
        }).AllowAnonymous();

        app.MapGet("/logout", async (HttpContext httpContext) =>
        {
            await httpContext.SignOutAsync(AuthConstants.CookieScheme);
            return Results.LocalRedirect("/login");
        }).AllowAnonymous();

        return app;
    }

    private static ClaimsPrincipal BuildAppPrincipal(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new("app_user_id", user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Email),
            new("validated_at", DateTime.UtcNow.Ticks.ToString()),
        };

        return new ClaimsPrincipal(new ClaimsIdentity(claims, AuthConstants.CookieScheme, ClaimTypes.Name, ClaimTypes.Role));
    }

    private static string GetRedirectPath(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return "/dashboard";
        }

        if (Uri.TryCreate(returnUrl, UriKind.Relative, out _)
            && returnUrl.StartsWith("/", StringComparison.Ordinal))
        {
            return returnUrl;
        }

        return "/dashboard";
    }

    sealed record LoginForm(string? Email, string? Password, string? ReturnUrl);
    sealed record RegisterForm(string? Email, string? Password, string? ConfirmPassword, string? FirstName, string? LastName, string? ReturnUrl);
}
