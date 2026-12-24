using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using SmartFinances.Services.User.Auth;

namespace SmartFinances.Web.Pages.Auth;

public partial class ResetPassword
{
    [Inject] private PasswordResetService PasswordResetService { get; set; } = null!;
    
    [Parameter, SupplyParameterFromQuery] 
    public string? Token { get; set; }

    [Parameter, SupplyParameterFromQuery]
    public string? Email { get; set; }

    private ResetPasswordModel Request { get; set; } = new();
    private bool IsLoading { get; set; }
    private bool IsSuccess { get; set; }
    private string? ErrorMessage { get; set; }
    private bool ShowPassword { get; set; }

    private void TogglePassword() => ShowPassword = !ShowPassword;

    private async Task HandleSubmit()
    {
        if (IsLoading || string.IsNullOrEmpty(Token)) return;
        
        IsLoading = true;
        ErrorMessage = null;

        if (Request.NewPassword != Request.ConfirmPassword)
        {
            ErrorMessage = "Passwords do not match.";
            IsLoading = false;
            return;
        }

        try
        {
            if (string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(Token))
            {
                ErrorMessage = "Invalid reset link.";
                IsLoading = false;
                return;
            }

            var result = await PasswordResetService.ConfirmPasswordResetAsync(Email, Token, Request.NewPassword);
            if (result.IsSuccess)
            {
                IsSuccess = true;
            }
            else
            {
                ErrorMessage = result.ErrorMessage ?? "Unable to reset password. The link may have expired.";
            }
        }
        catch (Exception)
        {
            ErrorMessage = "An unexpected error occurred. Please try again later.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public class ResetPasswordModel
    {
        [Required(ErrorMessage = "New password is required")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm your password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}

