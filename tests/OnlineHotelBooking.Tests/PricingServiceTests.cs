using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Application.Services;

namespace OnlineHotelBooking.Tests;

/// <summary>
/// T8 and T9 of the SRS, with the single room of Douala: 45 000 FCFA per night.
/// From 1 July to 31 August 2027: 58 500 FCFA, and 63 000 FCFA on Friday and Saturday nights.
/// </summary>
public class PricingServiceTests
{
    [Fact]
    public async Task T8_OutsideASeason_TheBasePriceApplies()
    {
        using var database = new TestDatabase();
        var roomTypeId = await GetSingleRoomAsync(database);

        var subtotal = await new PricingService(database.Factory)
            .GetRoomSubtotalAsync(roomTypeId, new DateTime(2027, 6, 7), new DateTime(2027, 6, 10));

        Assert.Equal(3 * 45_000m, subtotal);
    }

    [Fact]
    public async Task T8_InASeason_WeekendNightsHaveTheirOwnPrice()
    {
        using var database = new TestDatabase();
        var roomTypeId = await GetSingleRoomAsync(database);

        // Thursday 8 July to Sunday 11 July 2027: one normal night, then Friday and Saturday.
        var subtotal = await new PricingService(database.Factory)
            .GetRoomSubtotalAsync(roomTypeId, new DateTime(2027, 7, 8), new DateTime(2027, 7, 11));

        Assert.Equal(58_500m + 63_000m + 63_000m, subtotal);
    }

    [Fact]
    public async Task T8_StayThatEntersASeason_UsesThePriceOfEachNight()
    {
        using var database = new TestDatabase();
        var roomTypeId = await GetSingleRoomAsync(database);

        // The nights of 29 and 30 June, then 1 July (a Thursday).
        var subtotal = await new PricingService(database.Factory)
            .GetRoomSubtotalAsync(roomTypeId, new DateTime(2027, 6, 29), new DateTime(2027, 7, 2));

        Assert.Equal(45_000m + 45_000m + 58_500m, subtotal);
    }

    [Fact]
    public async Task T9_Total_IncludesTheServicesAndTheTaxes()
    {
        using var database = new TestDatabase();
        var roomTypeId = await GetSingleRoomAsync(database);
        await using var db = database.CreateContext();
        var breakfast = await db.HotelServices.FirstAsync(s => s.Name == "Breakfast" && s.Hotel.Name == "StayEase Douala");

        var price = await new PricingService(database.Factory).CalculateAsync(new StayPriceRequest(
            new DateTime(2027, 6, 7), new DateTime(2027, 6, 9), [roomTypeId], new Dictionary<int, int> { [breakfast.Id] = 2 }));

        Assert.Equal(2, price.Nights);
        Assert.Equal(90_000m, price.RoomsSubtotal);
        Assert.Equal(10_000m, price.ServicesSubtotal);
        Assert.Equal(19_250m, price.Taxes); // 19.25 % of 100 000
        Assert.Equal(119_250m, price.Total);
    }

    private static async Task<int> GetSingleRoomAsync(TestDatabase database)
    {
        await database.SeedAsync();
        await using var db = database.CreateContext();
        return (await db.RoomTypes.SingleAsync(t => t.Name == "Single" && t.Hotel.Name == "StayEase Douala")).Id;
    }
}