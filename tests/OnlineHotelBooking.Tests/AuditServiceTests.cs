using System.Text;
using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Application.Services;
using OnlineHotelBooking.Domain;

namespace OnlineHotelBooking.Tests;

public class AuditServiceTests
{
    [Fact]
    public async Task SavingTheSettings_AddsAnEntryWithTheUser()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var settings = new SettingsService(database.Factory, database.Audit);

        await settings.SaveAsync(new SettingsInput { FreeCancellationHours = 24, CancelFeePercent = 30, TaxPercent = 19.25m });

        var entry = Assert.Single((await database.Audit.GetEntriesAsync(new AuditQuery())).Items);
        Assert.Equal("Alain Admin", entry.UserName);
        Assert.Equal(Roles.Administrator, entry.Role);
        Assert.Equal(AuditTypes.Settings, entry.Type);
        Assert.Contains("24 h", entry.Action);
    }

    [Fact]
    public async Task SuspendingAHotel_AddsAnEntry()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        await using var db = database.CreateContext();
        var hotel = await db.Hotels.FirstAsync();

        await new HotelAdminService(database.Factory, database.Audit).SetActiveAsync(hotel.Id, false);

        var entry = Assert.Single((await database.Audit.GetEntriesAsync(new AuditQuery { Type = AuditTypes.Hotel })).Items);
        Assert.Equal($"Suspended {hotel.Name}", entry.Action);
        Assert.Equal(hotel.Id.ToString(), entry.EntityId);
    }

    [Fact]
    public async Task GetEntries_FiltersByTypeAndDate()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        await database.Audit.LogAsync(AuditTypes.Login, "Logged in", "1");
        await database.Audit.LogAsync(AuditTypes.Reservation, "Cancelled BK-1", 1);
        var today = DateTime.Today;

        var logins = await database.Audit.GetEntriesAsync(new AuditQuery { Type = AuditTypes.Login, From = today, To = today });
        var tomorrow = await database.Audit.GetEntriesAsync(new AuditQuery { From = today.AddDays(1) });

        Assert.Equal("Logged in", Assert.Single(logins.Items).Action);
        Assert.Empty(tomorrow.Items);
    }

    [Fact]
    public async Task ALongAction_IsCutToTheSizeOfTheColumn()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();

        await database.Audit.LogAsync(AuditTypes.Hotel, new string('x', 250), 1);

        Assert.Equal(100, (await database.Audit.GetEntriesAsync(new AuditQuery())).Items[0].Action.Length);
    }

    [Fact]
    public void Csv_NeverContainsAFormula()
    {
        var text = Encoding.UTF8.GetString(Csv.Create([["=1+1", "a \"quoted\" name"]]));

        Assert.Contains("\"'=1+1\"", text);
        Assert.Contains("\"a \"\"quoted\"\" name\"", text);
    }
}