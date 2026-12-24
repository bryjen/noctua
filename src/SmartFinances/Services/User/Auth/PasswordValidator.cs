using Microsoft.Extensions.Logging;

namespace SmartFinances.Services.User.Auth;

/// <summary>
/// Validates password strength according to security requirements
/// </summary>
public class PasswordValidator(ILogger<PasswordValidator> logger)
{
    private const int MinLength = 12;
    private const int MaxLength = 100;
    private const int MinUppercase = 1;
    private const int MinLowercase = 1;
    private const int MinDigits = 1;
    private const int MinSpecialChars = 1;

    public (bool IsValid, string? ErrorMessage) ValidatePassword(string password)
    {
        logger.LogDebug("ValidatePassword called");

        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Password validation failed: password is empty");
            return (false, "Password is required");
        }

        if (password.Length < MinLength)
        {
            logger.LogWarning("Password validation failed: password length {Length} < {MinLength}", password.Length, MinLength);
            return (false, $"Password must be at least {MinLength} characters long");
        }

        if (password.Length > MaxLength)
        {
            logger.LogWarning("Password validation failed: password length {Length} > {MaxLength}", password.Length, MaxLength);
            return (false, $"Password must not exceed {MaxLength} characters");
        }

        var hasUppercase = password.Any(char.IsUpper);
        if (!hasUppercase)
        {
            logger.LogWarning("Password validation failed: no uppercase letter");
            return (false, "Password must contain at least one uppercase letter");
        }

        var hasLowercase = password.Any(char.IsLower);
        if (!hasLowercase)
        {
            logger.LogWarning("Password validation failed: no lowercase letter");
            return (false, "Password must contain at least one lowercase letter");
        }

        var hasDigit = password.Any(char.IsDigit);
        if (!hasDigit)
        {
            logger.LogWarning("Password validation failed: no digit");
            return (false, "Password must contain at least one digit");
        }

        var specialChars = "!@#$%^&*()_+-=[]{}|;:,.<>?";
        var hasSpecialChar = password.Any(c => specialChars.Contains(c));
        if (!hasSpecialChar)
        {
            logger.LogWarning("Password validation failed: no special character");
            return (false, "Password must contain at least one special character (!@#$%^&*)");
        }

        logger.LogDebug("Password validation passed");
        return (true, null);
    }
}
