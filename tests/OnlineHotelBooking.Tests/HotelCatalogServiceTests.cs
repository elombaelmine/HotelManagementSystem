using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Application.Services;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Tests;

public class HotelCatalogServiceTests
{
    private static readonly DateTime Today = new(2030, 6, 1);

    private static StaySearch Stay(int adults = 2, int rooms = 1) => new()
    {
        CheckIn = new DateTime(2030, 6, 10),
        CheckOut = new DateTime(2030, 6, 12),
        Adults = adults,
        Rooms = rooms
    };

    [Fact]
    public async Task Search_ProposesTheCheapestRoomThatHoldsTheGuests()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();

        var result = await new HotelCatalogService(database.Factory).SearchAsync(new HotelSearchQuery { Stay = Stay(), City = "Douala" });

        // A single room is too small for two adults, so the double room is proposed.
        var hotel = Assert.Single(result.Items);
        Assert.Equal(67_500m, hotel.PricePerNight);
        Assert.Equal(135_000m, hotel.StayPrice);
    }

    [Fact]
    public async Task Search_WithoutEnoughFreeRooms_LeavesTheHotelOut()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        await using var db = database.CreateContext();
        foreach (var room in db.Rooms.Where(r => r.Hotel.City == "Kribi" && r.RoomType.Name != "Single"))
        {
            room.Status = RoomStatus.OutOfService;
        }
        await db.SaveChangesAsync();

        var result = await new HotelCatalogService(database.Factory).SearchAsync(new HotelSearchQuery { Stay = Stay() });

        Assert.Equal(["Douala", "Yaoundé"], result.Items.Select(h => h.City).Order());
    }

    [Fact]
    public async Task Search_AppliesTheFilters()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = new HotelCatalogService(database.Factory);
        var gym = (await service.GetSearchOptionsAsync()).Amenities.Single(a => a.Name == "Gym");

        var withGym = await service.SearchAsync(new HotelSearchQuery { Stay = Stay(), AmenityIds = [gym.Id] });
        var cheap = await service.SearchAsync(new HotelSearchQuery { Stay = Stay(), MaxPrice = 60_000m });
        var fourStars = await service.SearchAsync(new HotelSearchQuery { Stay = Stay(), Stars = [4] });
        var rated = await service.SearchAsync(new HotelSearchQuery { Stay = Stay(), MinRating = 4 });

        Assert.Equal("StayEase Yaoundé", Assert.Single(withGym.Items).Name);
        Assert.Equal("StayEase Kribi", Assert.Single(cheap.Items).Name);
        Assert.Equal("StayEase Douala", Assert.Single(fourStars.Items).Name);
        Assert.Empty(rated.Items);
    }

    [Fact]
    public async Task SuspendedHotel_IsNeverShown()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        await using var db = database.CreateContext();
        var hotel = await db.Hotels.SingleAsync(h => h.City == "Kribi");
        hotel.Status = HotelStatus.Suspended;
        await db.SaveChangesAsync();
        var service = new HotelCatalogService(database.Factory);

        Assert.Null(await service.GetHotelAsync(hotel.Id, Stay()));
        Assert.DoesNotContain(await service.GetDestinationsAsync(), d => d.City == "Kribi");
        Assert.DoesNotContain((await service.SearchAsync(new HotelSearchQuery { Stay = Stay() })).Items, h => h.Id == hotel.Id);
    }

    [Fact]
    public async Task Hotel_TellsWhyARoomCannotBeBooked()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        await using var db = database.CreateContext();
        var hotelId = (await db.Hotels.SingleAsync(h => h.City == "Douala")).Id;

        // Six adults in three rooms: a single is too small, three doubles are free, but there are only two suites.
        var hotel = await new HotelCatalogService(database.Factory).GetHotelAsync(hotelId, Stay(adults: 6, rooms: 3));

        Assert.Equal(
            [RoomOfferStatus.TooSmall, RoomOfferStatus.Available, RoomOfferStatus.SoldOut],
            hotel!.Rooms.Select(r => r.Status));
    }

    [Fact]
    public void Stay_WithWrongDates_HasAnError()
    {
        Assert.Null(Stay().GetError(Today));
        Assert.NotNull(new StaySearch { CheckIn = Today, CheckOut = Today }.GetError(Today));
        Assert.NotNull(new StaySearch { CheckIn = Today.AddDays(-1), CheckOut = Today.AddDays(1) }.GetError(Today));
        Assert.NotNull(new StaySearch { CheckIn = Today, CheckOut = Today.AddDays(31) }.GetError(Today));
    }
}