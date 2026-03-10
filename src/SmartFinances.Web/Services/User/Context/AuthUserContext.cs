using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace SmartFinances.Web.Services.User.Context;

public sealed class AuthUserContext(AuthenticationStateProvider authenticationStateProvider) : IUserContext
{
    private const string AppUserIdClaimType = "app_user_id";

    public async Task<Guid> GetCurrentUserIdAsync()
    {
        var authState = await authenticationStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;

        if (user.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException("User is not authenticated");
        }

        var appUserId = user.FindFirst(AppUserIdClaimType)?.Value;
        if (Guid.TryParse(appUserId, out var parsedAppUserId))
        {
            return parsedAppUserId;
        }

        var idValue = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(idValue, out var userId))
        {
            return userId;
        }

        throw new UnauthorizedAccessException("Authenticated user is missing a valid user id claim");
    }
}
