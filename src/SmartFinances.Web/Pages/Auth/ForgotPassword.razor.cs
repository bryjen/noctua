using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using SmartFinances.Services.User.Auth;

namespace SmartFinances.Web.Pages.Auth;

public partial class ForgotPassword
{
    [Inject] private PasswordResetService PasswordResetService { get; set; } = null!;
    
    private ForgotPasswordModel Request { get; set; } = new();
    private bool IsLoading { get; set; }
    private bool IsSubmitted { get; set; }
    private string? ErrorMessage { get; set; }

    private async Task HandleSubmit()
    {
        if (IsLoading) return;
        
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            await PasswordResetService.RequestPasswordResetAsync(Request.Email);
            IsSubmitted = true;
        }
        catch (Exception)
        {
            ErrorMessage = "An unexpected error occurred. Please try again later.";
            // Logger could be injected here if needed for debugging
        }
        finally
        {
            IsLoading = false;
        }
    }

    public class ForgotPasswordModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; } = string.Empty;
    }
}

