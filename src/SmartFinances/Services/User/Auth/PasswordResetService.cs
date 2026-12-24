using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Components;
using SmartFinances.Models.Enums.Identity;
using AppUser = SmartFinances.Models.Identity.User;
using SmartFinances.Services.Email;

namespace SmartFinances.Services.User.Auth;

public class PasswordResetService(
    UserManager<AppUser> userManager,
    EmailService emailService,
    NavigationManager navigationManager)
{
    public async Task RequestPasswordResetAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || user.Provider != AuthProvider.Local)
        {
            return; // Don't reveal if email exists or is external
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        
        var baseUrl = navigationManager.BaseUri.TrimEnd('/');
        var resetUrl = $"{baseUrl}/reset-password?token={Uri.EscapeDataString(token)}&email={Uri.EscapeDataString(email)}";
        await emailService.SendPasswordResetEmailAsync(email, resetUrl, CancellationToken.None);
    }
    
    public async Task<PasswordResetResult> ConfirmPasswordResetAsync(string email, string token, string newPassword)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || user.Provider != AuthProvider.Local)
        {
            return PasswordResetResult.Failure("Invalid request.");
        }

        var result = await userManager.ResetPasswordAsync(user, token, newPassword);
        if (result.Succeeded)
        {
            return PasswordResetResult.Success();
        }

        return PasswordResetResult.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}

public record PasswordResetResult(bool IsSuccess, string? ErrorMessage)
{
    public static PasswordResetResult Success() => new(true, null);
    public static PasswordResetResult Failure(string errorMessage) => new(false, errorMessage);
}


