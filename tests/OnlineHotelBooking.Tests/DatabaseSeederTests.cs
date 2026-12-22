using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Domain;

namespace OnlineHotelBooking.Tests;

public class DatabaseSeederTests
{
    [Fact]
    public async Task Seed_CreatesOneAccountPerRole()
    {
        using var database = new TestDatabase();

        await database.SeedAsync();

        await using var db = database.CreateContext();
        var accountsPerRole = await (
            from userRole in db.UserRoles
            join role in db.Roles on userRole.RoleId equals role.Id
            group userRole by role.Name into g
            select new { Role = g.Key, Count = g.Count() }).ToListAsync();

        Assert.Equal(Roles.All.Order(), accountsPerRole.Select(r => r.Role).Order());
        Assert.All(accountsPerRole, r => Assert.Equal(1, r.Count));
    }

    [Fact]
    public async Task Seed_RunTwice_DoesNotDuplicateData()
    {
        using var database = new TestDatabase();

        await database.SeedAsync();
        await database.SeedAsync();

        await using var db = database.CreateContext();
        Assert.Equal(4, await db.Users.CountAsync());
        Assert.Equal(3, await db.Hotels.CountAsync());
        Assert.Equal(1, await db.PlatformSettings.CountAsync());
    }
}
