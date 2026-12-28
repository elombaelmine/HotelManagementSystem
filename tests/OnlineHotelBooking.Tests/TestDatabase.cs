using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Application.Services;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Tests;

/// <summary>
/// A temporary in-memory database for one test, so tests need no SQL Server.
/// Pass <see cref="Factory"/> to the service you are testing.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ServiceProvider _provider;

    public TestDatabase()
    {
        // The in-memory database lives as long as this connection stays open.
        _connection.Open();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddDbContextFactory<ApplicationDbContext>(options => options.UseSqlite(_connection));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.AddScoped<DatabaseSeeder>();
        _provider = services.BuildServiceProvider();

        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    public IDbContextFactory<ApplicationDbContext> Factory =>
        _provider.GetRequiredService<IDbContextFactory<ApplicationDbContext>>();

    /// <summary>For services that need UserManager.</summary>
    public IServiceScopeFactory ScopeFactory => _provider.GetRequiredService<IServiceScopeFactory>();

    /// <summary>For services that write in the audit log. The user is the sample administrator.</summary>
    public IAuditService Audit => new AuditService(Factory, new SampleAdministrator(Factory), TimeProvider.System);

    public ApplicationDbContext CreateContext() => Factory.CreateDbContext();

    /// <summary>Adds the same roles, accounts and hotels as the real application.</summary>
    public async Task SeedAsync()
    {
        using var scope = _provider.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedRolesAndSettingsAsync();
        await seeder.SeedDemoDataAsync();
    }

    public void Dispose()
    {
        _provider.Dispose();
        _connection.Dispose();
    }

    private sealed class SampleAdministrator(IDbContextFactory<ApplicationDbContext> factory) : ICurrentUser
    {
        public async Task<string?> GetIdAsync()
        {
            await using var db = await factory.CreateDbContextAsync();
            return (await db.Administrators.FirstOrDefaultAsync())?.Id;
        }
    }
}