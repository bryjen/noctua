using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;

namespace SmartFinances.Web.Services;

public sealed class CurrentUserService(AppDbContext db) : ICurrentUserService
{
    public async Task<int> GetCurrentUserIdAsync()
    {
        // Check if user 1 already exists
        var exists = await db.Database.ExecuteSqlRawAsync(
            "INSERT OR IGNORE INTO Users (Id, CreatedAtUtc) VALUES (1, datetime('now'))");

        return 1;
    }
}
