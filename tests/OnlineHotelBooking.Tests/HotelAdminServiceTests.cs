using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Application.Services;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Tests;

public class HotelAdminServiceTests
{
    [Fact]
    public async Task GetHotels_FilteredByCity_ReturnsOnlyThatCity()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = new HotelAdminService(database.Factory, database.Audit);

        var result = await service.GetHotelsAsync(new HotelListQuery { City = "Kribi" });

        var hotel = Assert.Single(result.Items);
        Assert.Equal("StayEase Kribi", hotel.Name);
    }

    [Fact]
    public async Task GetHotels_SearchedByManager_ReturnsTheHotelsOfThatManager()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = new HotelAdminService(database.Factory, database.Audit);

        var result = await service.GetHotelsAsync(new HotelListQuery { Search = "Marie" });

        Assert.Equal(["StayEase Douala", "StayEase Yaoundé"], result.Items.Select(h => h.Name));
    }

    [Fact]
    public async Task GetHotels_SecondPage_ReturnsTheRemainingHotels()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = new HotelAdminService(database.Factory, database.Audit);

        var result = await service.GetHotelsAsync(new HotelListQuery { Page = 2, PageSize = 2 });

        Assert.Single(result.Items);
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
    }

    [Fact]
    public async Task CreateHotel_WithNewName_SavesTheHotel()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = new HotelAdminService(database.Factory, database.Audit);

        var error = await service.CreateHotelAsync(NewHotel("StayEase Buea"));

        Assert.Null(error);
        await using var db = database.CreateContext();
        var hotel = await db.Hotels.SingleAsync(h => h.Name == "StayEase Buea");
        Assert.Equal("Buea", hotel.City);
        Assert.Equal(HotelStatus.Active, hotel.Status);
    }

    [Fact]
    public async Task CreateHotel_WithExistingName_IsRejected()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = new HotelAdminService(database.Factory, database.Audit);

        var error = await service.CreateHotelAsync(NewHotel("StayEase Douala"));

        Assert.NotNull(error);
        await using var db = database.CreateContext();
        Assert.Equal(3, await db.Hotels.CountAsync());
    }

    [Fact]
    public async Task UpdateHotel_ReplacesTheAmenities()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = new HotelAdminService(database.Factory, database.Audit);
        var id = await GetHotelIdAsync(database, "StayEase Kribi");
        var pool = (await service.GetFormOptionsAsync()).Amenities.Single(a => a.Name == "Pool");

        var input = await service.GetHotelAsync(id);
        input!.AmenityIds = [pool.Id];
        var error = await service.UpdateHotelAsync(id, input);

        Assert.Null(error);
        var saved = await service.GetHotelAsync(id);
        Assert.Equal([pool.Id], saved!.AmenityIds);
    }

    [Fact]
    public async Task SetActive_False_SuspendsTheHotel()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = new HotelAdminService(database.Factory, database.Audit);
        var id = await GetHotelIdAsync(database, "StayEase Kribi");

        await service.SetActiveAsync(id, false);

        await using var db = database.CreateContext();
        Assert.Equal(HotelStatus.Suspended, (await db.Hotels.SingleAsync(h => h.Id == id)).Status);
    }

    [Fact]
    public async Task DeleteHotel_WithRooms_IsRejected()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = new HotelAdminService(database.Factory, database.Audit);
        var id = await GetHotelIdAsync(database, "StayEase Douala");

        var error = await service.DeleteHotelAsync(id);

        Assert.NotNull(error);
        await using var db = database.CreateContext();
        Assert.True(await db.Hotels.AnyAsync(h => h.Id == id));
    }

    [Fact]
    public async Task DeleteHotel_WithoutRooms_RemovesTheHotel()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = new HotelAdminService(database.Factory, database.Audit);
        await service.CreateHotelAsync(NewHotel("StayEase Buea"));
        var id = await GetHotelIdAsync(database, "StayEase Buea");

        var error = await service.DeleteHotelAsync(id);

        Assert.Null(error);
        await using var db = database.CreateContext();
        Assert.False(await db.Hotels.AnyAsync(h => h.Id == id));
    }

    private static HotelInput NewHotel(string name) => new()
    {
        Name = name,
        Stars = 4,
        City = "Buea",
        Address = "Molyko",
        PhoneNumber = "+237 600 000 000",
        Email = "buea@stayease.test"
    };

    private static async Task<int> GetHotelIdAsync(TestDatabase database, string name)
    {
        await using var db = database.CreateContext();
        return (await db.Hotels.SingleAsync(h => h.Name == name)).Id;
    }
}