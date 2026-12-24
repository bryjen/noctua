using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SmartFinances.Web.Configuration;
using SmartFinances.Configuration.Options;
using SmartFinances.Models;
using SmartFinances.Models.Identity;
using SmartFinances.Models.Enums.Identity;
using SmartFinances.Services.User.Auth;

namespace SmartFinances.Web.Controllers.Auth;

[ApiController]
[Route("api/auth")]
[SuppressMessage("ReSharper", "ArrangeTypeMemberModifiers")]
public class AuthController(
    SignInManager<User> signInManager,
    AuthService authService,
    IConfiguration configuration,
    IWebHostEnvironment environment) : ControllerBase
{
    private readonly IWebHostEnvironment _environment = environment;
    private readonly OAuthSettings _oauthSettings = configuration.GetSection(OAuthSettings.SectionName).Get<OAuthSettings>() ?? new OAuthSettings();
    private readonly LocalAuthOptions _localAuthOptions = configuration.GetSection(LocalAuthOptions.SectionName).Get<LocalAuthOptions>() ?? new LocalAuthOptions();
    private readonly bool _hasGoogleAuth = !string.IsNullOrWhiteSpace(configuration.GetSection(OAuthSettings.SectionName).Get<OAuthSettings>()?.Google.ClientId);
    private readonly bool _hasMicrosoftAuth = !string.IsNullOrWhiteSpace(configuration.GetSection(OAuthSettings.SectionName).Get<OAuthSettings>()?.Microsoft.ClientId);

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromForm] LoginForm request)
    {
        var redirectPath = GetRedirectPath(request.ReturnUrl);
        var result = await authService.LoginAsync(request.Email ?? string.Empty, request.Password ?? string.Empty);

        if (!result.Success || result.User == null)
        {
            var errorMsg = result.ErrorMessage == "Please confirm your email before logging in."
                ? "email_unconfirmed"
                : "invalid_credentials";
            return LocalRedirect($"/login?error={errorMsg}&returnUrl={Uri.EscapeDataString(redirectPath)}");
        }

        await signInManager.SignInAsync(result.User, isPersistent: true);
        return LocalRedirect(redirectPath);
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromForm] RegisterForm request)
    {
        var redirectPath = GetRedirectPath(request.ReturnUrl);

        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
        {
            return LocalRedirect($"/register?error=missing_name&returnUrl={Uri.EscapeDataString(redirectPath)}");
        }

        if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
        {
            return LocalRedirect($"/register?error=password_mismatch&returnUrl={Uri.EscapeDataString(redirectPath)}");
        }

        var result = await authService.RegisterAsync(
            request.Email ?? string.Empty,
            request.Password ?? string.Empty,
            request.FirstName,
            request.LastName,
            (userId, token) =>
            {
                var httpRequest = Request;
                var baseUrl = $"{httpRequest.Scheme}://{httpRequest.Host}";
                var callbackUrl = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(
                    $"{baseUrl}/confirm-email",
                    new Dictionary<string, string?> { ["userId"] = userId, ["token"] = token });
                return callbackUrl;
            });

        if (!result.Success || result.User == null)
        {
            var errorMessage = Uri.EscapeDataString(result.ErrorMessage ?? "Unable to create account");
            return LocalRedirect($"/register?error={errorMessage}&returnUrl={Uri.EscapeDataString(redirectPath)}");
        }

        if (_localAuthOptions.RequireEmailConfirmationForSignIn)
        {
            return LocalRedirect($"/login?info=check_email&returnUrl={Uri.EscapeDataString(redirectPath)}");
        }

        await signInManager.SignInAsync(result.User, isPersistent: true);
        return LocalRedirect(redirectPath);
    }

    [HttpGet("external-login")]
    [AllowAnonymous]
    public IActionResult ExternalLogin(string provider, string? returnUrl)
    {
        var redirectPath = GetRedirectPath(returnUrl);

        var scheme = provider.Equals("google", StringComparison.OrdinalIgnoreCase) ? AuthConstants.GoogleScheme
            : provider.Equals("microsoft", StringComparison.OrdinalIgnoreCase) ? AuthConstants.MicrosoftScheme
            : null;

        if (scheme is null)
        {
            return BadRequest("Unknown provider.");
        }

        if ((scheme == AuthConstants.GoogleScheme && !_hasGoogleAuth)
            || (scheme == AuthConstants.MicrosoftScheme && !_hasMicrosoftAuth))
        {
            return BadRequest("Provider is not configured.");
        }

        var properties = signInManager.ConfigureExternalAuthenticationProperties(scheme, $"/api/auth/external-callback?returnUrl={Uri.EscapeDataString(redirectPath)}");
        properties.Items["provider"] = scheme;

        return Challenge(properties, new[] { scheme });
    }

    [HttpGet("external-callback")]
    [AllowAnonymous]
    public async Task<IActionResult> ExternalCallback(string? returnUrl)
    {
        var redirectPath = GetRedirectPath(returnUrl);

        var externalAuthResult = await signInManager.GetExternalLoginInfoAsync();
        if (externalAuthResult == null)
        {
            return LocalRedirect($"/login?error=external_auth_failed&returnUrl={Uri.EscapeDataString(redirectPath)}");
        }

        var provider = externalAuthResult.LoginProvider;
        var authProvider = string.Equals(provider, AuthConstants.GoogleScheme, StringComparison.OrdinalIgnoreCase)
            ? AuthProvider.Google
            : AuthProvider.Microsoft;

        var externalPrincipal = externalAuthResult.Principal;
        var providerUserId = externalPrincipal.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier)
                             ?? externalPrincipal.FindFirstValue("sub")
                             ?? externalPrincipal.FindFirstValue("oid");
        var email = externalPrincipal.FindFirstValue(System.Security.Claims.ClaimTypes.Email)
                    ?? externalPrincipal.FindFirstValue("email");
        var firstName = externalPrincipal.FindFirstValue(System.Security.Claims.ClaimTypes.GivenName)
                        ?? externalPrincipal.FindFirstValue("given_name");
        var lastName = externalPrincipal.FindFirstValue(System.Security.Claims.ClaimTypes.Surname)
                       ?? externalPrincipal.FindFirstValue("family_name");
        var avatarUrl = externalPrincipal.FindFirstValue("picture")
                        ?? externalPrincipal.FindFirstValue("avatar")
                        ?? externalPrincipal.FindFirstValue("avatar_url");

        if (string.IsNullOrWhiteSpace(providerUserId) || string.IsNullOrWhiteSpace(email))
        {
            return LocalRedirect($"/login?error=external_auth_failed&returnUrl={Uri.EscapeDataString(redirectPath)}");
        }

        var appUserResult = await authService.FindOrCreateExternalUserAsync(authProvider, providerUserId, email, firstName, lastName, avatarUrl);
        if (!appUserResult.Success || appUserResult.User is null)
        {
            return LocalRedirect($"/login?error=external_auth_failed&returnUrl={Uri.EscapeDataString(redirectPath)}");
        }

        await signInManager.SignInAsync(appUserResult.User, isPersistent: true);

        return LocalRedirect(redirectPath);
    }

    [HttpGet("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return LocalRedirect("/login");
    }

    private static string GetRedirectPath(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return "/overview";
        }

        if (Uri.TryCreate(returnUrl, UriKind.Relative, out _)
            && returnUrl.StartsWith("/", StringComparison.Ordinal))
        {
            return returnUrl;
        }

        return "/overview";
    }

    public sealed record LoginForm(string? Email, string? Password, string? ReturnUrl);
    public sealed record RegisterForm(string? Email, string? Password, string? ConfirmPassword, string? FirstName, string? LastName, string? ReturnUrl);
}


