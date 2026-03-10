using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartFinances.Web.Configuration.Options;
using SmartFinances.Web.Data;

namespace SmartFinances.Web.Pages.Dashboard.Settings;

public class GeneralBase : ComponentBase
{
    [Inject]
    protected AuthenticationStateProvider AuthenticationStateProvider { get; set; } = null!;

    [Inject]
    protected AppDbContext DbContext { get; set; } = null!;

    [Inject]
    protected IOptions<AuthModeOptions> AuthModeOptions { get; set; } = null!;

    protected string AccentColor { get; set; } = "zinc";
    protected string FontSize { get; set; } = "default";
    protected string Currency { get; set; } = "CAD";
    protected string DateFormat { get; set; } = "MM/DD/YYYY";

    protected string AccountEmail { get; set; } = "Not signed in";
    protected string AccountUserId { get; set; } = "-";
    protected string AccountProvider { get; set; } = "Unknown";
    protected string AuthMethod { get; set; } = "None";
    protected string AuthModeLabel => AuthModeOptions.Value.Mode;

    protected static readonly (string Name, string Hex)[] AccentColors =
    [
        ("zinc", "#71717a"),
        ("blue", "#3b82f6"),
        ("violet", "#8b5cf6"),
        ("rose", "#f43f5e"),
        ("orange", "#f97316"),
        ("green", "#22c55e"),
    ];

    protected override async Task OnInitializedAsync()
    {
        var state = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        var user = state.User;

        if (!(user.Identity?.IsAuthenticated ?? false))
        {
            return;
        }

        AccountEmail = user.FindFirstValue(ClaimTypes.Email)
                       ?? user.Identity?.Name
                       ?? "Unknown";

        AccountUserId = user.FindFirstValue("app_user_id")
                        ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? "-";

        AuthMethod = user.Identity?.AuthenticationType ?? "Unknown";

        if (!Guid.TryParse(AccountUserId, out var userId))
        {
            return;
        }

        var provider = await DbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.Provider)
            .FirstOrDefaultAsync();

        AccountProvider = provider.ToString();
    }
}
