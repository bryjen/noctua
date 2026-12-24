using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartFinances.Configuration.Options;
using SmartFinances.Models.Enums.Identity;
using AppUser = SmartFinances.Models.Identity.User;
using SmartFinances.Services.Email;

namespace SmartFinances.Services.User.Auth;

/// <summary>
/// Service wrapper around Identity UserManager for high-level auth operations.
/// </summary>
public sealed class AuthService(
    UserManager<AppUser> userManager,
    EmailService emailService,
    ILogger<AuthService> logger,
    IOptions<LocalAuthOptions> localAuthOptions)
{
    private readonly LocalAuthOptions _localAuth = localAuthOptions.Value;
    public async Task<AuthOperationResult> RegisterAsync(
        string email, 
        string password, 
        string? firstName, 
        string? lastName,
        Func<string, string, string> callbackUrlGenerator)
    {
        logger.LogInformation("RegisterAsync called for email: {Email}", email);

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            Provider = AuthProvider.Local,
            FirstName = firstName,
            LastName = lastName,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(e => e.Description));
            logger.LogWarning("Registration failed for email {Email}: {Errors}", email, errors);
            return AuthOperationResult.Failed(errors);
        }

        logger.LogInformation("User created successfully: {UserId}. Handling email confirmation.", user.Id);

        // TODO: Local users keep EmailConfirmed false until /confirm-email; OAuth users are created with
        // EmailConfirmed true. Password reset still uses email independently of this flag.
        if (_localAuth.RequireEmailConfirmationForSignIn)
        {
            try
            {
                var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
                var callbackUrl = callbackUrlGenerator(user.Id.ToString(), token);

                await emailService.SendConfirmationEmailAsync(email, callbackUrl);
                logger.LogInformation("Confirmation email sent to {Email}", email);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send confirmation email to {Email}", email);
            }
        }

        return AuthOperationResult.Succeeded(user);
    }

    public async Task<AuthOperationResult> LoginAsync(string email, string password)
    {
        logger.LogInformation("LoginAsync called for email: {Email}", email);

        var user = await userManager.FindByEmailAsync(email);
        if (user == null || user.Provider != AuthProvider.Local)
        {
            return AuthOperationResult.Failed("Invalid email or password");
        }

        var isPasswordValid = await userManager.CheckPasswordAsync(user, password);
        if (!isPasswordValid)
        {
            return AuthOperationResult.Failed("Invalid email or password");
        }

        if (_localAuth.RequireEmailConfirmationForSignIn && !user.EmailConfirmed)
        {
            return AuthOperationResult.Failed("Please confirm your email before logging in.");
        }

        return AuthOperationResult.Succeeded(user);
    }

    public async Task<AuthOperationResult> FindOrCreateExternalUserAsync(
        AuthProvider provider,
        string providerUserId,
        string email,
        string? firstName = null,
        string? lastName = null,
        string? avatarUrl = null)
    {
        logger.LogInformation("FindOrCreateExternalUserAsync for {Provider}, email {Email}", provider, email);

        var user = await userManager.FindByLoginAsync(provider.ToString(), providerUserId);
        if (user == null)
        {
            // Check if email exists
            user = await userManager.FindByEmailAsync(email);
            if (user != null)
            {
                return AuthOperationResult.Failed("An account with this email already exists. Use your existing login method.");
            }

            user = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true, // Trust external provider for email confirmation
                Provider = provider,
                ProviderUserId = providerUserId,
                FirstName = firstName,
                LastName = lastName,
                AvatarUrl = avatarUrl,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(user);
            if (!result.Succeeded)
            {
                return AuthOperationResult.Failed(string.Join(" ", result.Errors.Select(e => e.Description)));
            }

            await userManager.AddLoginAsync(user, new UserLoginInfo(provider.ToString(), providerUserId, provider.ToString()));
        }

        return AuthOperationResult.Succeeded(user);
    }
}

public sealed record AuthOperationResult(bool Success, string? ErrorMessage, AppUser? User)
{
    public static AuthOperationResult Succeeded(AppUser user) => new(true, null, user);
    public static AuthOperationResult Failed(string errorMessage) => new(false, errorMessage, null);
}


