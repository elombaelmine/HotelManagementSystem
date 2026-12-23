using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Application.Services;
using OnlineHotelBooking.Domain.Entities;

namespace OnlineHotelBooking.Tests;

/// <summary>T10 and T11 of the SRS. The sample settings are 48 hours and a fee of 20 %.</summary>
public class CancellationPolicyTests
{
    private static readonly Reservation Reservation = new()
    {
        CheckInDate = new DateTime(2027, 5, 20),
        CheckOutDate = new DateTime(2027, 5, 22),
        TotalAmount = 100_000m
    };

    [Fact]
    public async Task T10_CancelledBeforeTheDeadline_NoFee()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var policy = new CancellationPolicy(database.Factory);

        var fee = await policy.GetFeeAsync(Reservation, new DateTime(2027, 5, 17, 23, 0, 0));

        Assert.Equal(0m, fee);
    }

    [Fact]
    public async Task T11_CancelledAfterTheDeadline_ConfiguredFee()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var policy = new CancellationPolicy(database.Factory);

        var fee = await policy.GetFeeAsync(Reservation, new DateTime(2027, 5, 18, 1, 0, 0));

        Assert.Equal(20_000m, fee);
    }

    [Fact]
    public async Task ChangedSettings_AreUsedByThePolicy()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var settings = new SettingsService(database.Factory, database.Audit);
        var policy = new CancellationPolicy(database.Factory);

        await settings.SaveAsync(new SettingsInput { FreeCancellationHours = 24, CancelFeePercent = 50, TaxPercent = 19.25m });

        Assert.Equal(0m, await policy.GetFeeAsync(Reservation, new DateTime(2027, 5, 18, 1, 0, 0)));
        Assert.Equal(50_000m, await policy.GetFeeAsync(Reservation, new DateTime(2027, 5, 19, 1, 0, 0)));
    }
}