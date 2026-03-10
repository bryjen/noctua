using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models.User;
using AppUser = SmartFinances.Web.Models.User.User;

namespace SmartFinances.Web.Services.User.Auth;

public sealed class AuthService(
    AppDbContext context,
    PasswordValidator passwordValidator,
    ILogger<AuthService> logger)
{
    public async Task<AuthOperationResult> RegisterAsync(string email, string password, string? firstName = null, string? lastName = null)
    {
        logger.LogInformation("RegisterAsync called for email: {Email}", email);
        var normalizedEmail = NormalizeEmail(email);
        logger.LogDebug("Normalized email: {NormalizedEmail}", normalizedEmail);

        var (isPasswordValid, passwordError) = passwordValidator.ValidatePassword(password);
        if (!isPasswordValid)
        {
            logger.LogWarning("Password validation failed for email {Email}: {Error}", email, passwordError);
            return AuthOperationResult.Failed(passwordError ?? "Invalid password");
        }
        logger.LogDebug("Password validation passed for email {Email}", email);

        var emailAlreadyExists = await context.Users.AnyAsync(u => u.Email == normalizedEmail);
        if (emailAlreadyExists)
        {
            logger.LogWarning("Registration failed - email already exists: {Email}", normalizedEmail);
            return AuthOperationResult.Failed("An account with this email already exists");
        }
        logger.LogDebug("Email is available: {Email}", normalizedEmail);

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12),
            Provider = AuthProvider.Local,
            ProviderUserId = null,
            FirstName = firstName,
            LastName = lastName,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        logger.LogDebug("Creating new user {UserId} with email {Email}", user.Id, user.Email);

        context.Users.Add(user);
        await context.SaveChangesAsync();
        logger.LogInformation("User registered successfully: {UserId} | {Email}", user.Id, user.Email);

        return AuthOperationResult.Succeeded(user);
    }

    public async Task<AuthOperationResult> LoginAsync(string email, string password)
    {
        logger.LogInformation("LoginAsync called for email: {Email}", email);
        var normalizedEmail = NormalizeEmail(email);
        logger.LogDebug("Normalized email: {NormalizedEmail}", normalizedEmail);

        var user = await context.Users
            .FirstOrDefaultAsync(u => u.Provider == AuthProvider.Local && u.Email == normalizedEmail);

        if (user?.PasswordHash == null)
        {
            logger.LogWarning("Login failed - user not found or no password hash: {Email}", normalizedEmail);
            return AuthOperationResult.Failed("Invalid email or password");
        }
        logger.LogDebug("User found in database: {UserId} | {Email}", user.Id, user.Email);

        var isPasswordValid = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
        if (!isPasswordValid)
        {
            logger.LogWarning("Login failed - invalid password: {Email}", normalizedEmail);
            return AuthOperationResult.Failed("Invalid email or password");
        }
        logger.LogInformation("User logged in successfully: {UserId} | {Email}", user.Id, user.Email);

        return AuthOperationResult.Succeeded(user);
    }

    public async Task<AuthOperationResult> FindOrCreateExternalUserAsync(
        AuthProvider provider,
        string providerUserId,
        string email,
        string? firstName = null,
        string? lastName = null)
    {
        logger.LogInformation("FindOrCreateExternalUserAsync called for provider {Provider}, email {Email}", provider, email);

        if (provider == AuthProvider.Local)
        {
            logger.LogWarning("FindOrCreateExternalUserAsync called with Local provider (invalid)");
            return AuthOperationResult.Failed("Local provider is not valid for external login");
        }

        if (string.IsNullOrWhiteSpace(providerUserId) || string.IsNullOrWhiteSpace(email))
        {
            logger.LogWarning("FindOrCreateExternalUserAsync missing required fields: provider={Provider}", provider);
            return AuthOperationResult.Failed("External authentication payload is missing required fields");
        }

        var normalizedEmail = NormalizeEmail(email);
        logger.LogDebug("Normalized email: {NormalizedEmail}", normalizedEmail);

        var user = await context.Users
            .FirstOrDefaultAsync(u => u.Provider == provider && u.ProviderUserId == providerUserId);

        if (user == null)
        {
            logger.LogDebug("User not found for provider {Provider}, checking if email exists", provider);
            var existingByEmail = await context.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);
            if (existingByEmail != null)
            {
                logger.LogWarning("External user creation failed - email already exists: {Email}", normalizedEmail);
                return AuthOperationResult.Failed("An account with this email already exists. Use your existing login method.");
            }

            var newUserId = Guid.NewGuid();
            user = new AppUser
            {
                Id = newUserId,
                Email = normalizedEmail,
                PasswordHash = null,
                Provider = provider,
                ProviderUserId = providerUserId,
                FirstName = firstName,
                LastName = lastName,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            logger.LogDebug("Creating new external user {UserId} with email {Email} from provider {Provider}", newUserId, normalizedEmail, provider);

            context.Users.Add(user);
            await context.SaveChangesAsync();
            logger.LogInformation("External user created successfully: {UserId} | {Email} | {Provider}", newUserId, normalizedEmail, provider);
        }
        else
        {
            logger.LogInformation("Existing external user found: {UserId} | {Email} | {Provider}", user.Id, user.Email, provider);
        }

        return AuthOperationResult.Succeeded(user);
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }
}

public sealed record AuthOperationResult(bool Success, string? ErrorMessage, AppUser? User)
{
    public static AuthOperationResult Succeeded(AppUser user) => new(true, null, user);

    public static AuthOperationResult Failed(string errorMessage) => new(false, errorMessage, null);
}
