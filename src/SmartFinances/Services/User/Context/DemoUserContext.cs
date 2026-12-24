using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartFinances.Configuration.Options;
using SmartFinances.Data;
using SmartFinances.Models.Enums.Identity;
using AppUser = SmartFinances.Models.Identity.User;

namespace SmartFinances.Services.User.Context;

public sealed class DemoUserContext(
    IDbContextFactory<AppDbContext> dbFactory,
    IOptions<AuthModeOptions> authModeOptions) : IUserContext
{
    public async Task<Guid> GetCurrentUserIdAsync()
    {
        var opts = authModeOptions.Value;
        var userId = opts.DemoUserId;

        await using var db = await dbFactory.CreateDbContextAsync();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            user = new AppUser
            {
                Id = userId,
                UserName = opts.DemoEmail,
                Email = opts.DemoEmail,
                Provider = AuthProvider.Local,
                PasswordHash = null,
                FirstName = "Demo",
                LastName = "User",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        return userId;
    }
}


