using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartFinances.Web.Configuration.Options;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models.User;
using AppUser = SmartFinances.Web.Models.User.User;

namespace SmartFinances.Web.Services.User.Context;

public sealed class DemoUserContext(
    AppDbContext db,
    IOptions<AuthModeOptions> authModeOptions) : IUserContext
{
    public async Task<Guid> GetCurrentUserIdAsync()
    {
        var opts = authModeOptions.Value;
        var userId = opts.DemoUserId;

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            user = new AppUser
            {
                Id = userId,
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
