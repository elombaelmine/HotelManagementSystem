using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Services;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Tests;

/// <summary>T4 to T7 of the SRS. Each test books one room from 10 to 13 June 2030, then asks if it is free.</summary>
public class AvailabilityServiceTests
{
    private static readonly DateTime CheckIn = new(2030, 6, 10);
    private static readonly DateTime CheckOut = new(2030, 6, 13);

    [Fact]
    public async Task T4_OverlappingStay_RoomIsNotAvailable()
    {
        using var database = new TestDatabase();
        var roomId = await BookRoomAsync(database, ReservationStatus.Confirmed);
        var service = new AvailabilityService(database.Factory);

        Assert.False(await service.IsRoomAvailableAsync(roomId, CheckIn.AddDays(1), CheckOut.AddDays(1)));
        Assert.False(await service.IsRoomAvailableAsync(roomId, CheckIn.AddDays(-1), CheckOut.AddDays(1)));
    }

    [Fact]
    public async Task T5_StayThatStartsWhenTheOtherGuestLeaves_RoomIsAvailable()
    {
        using var database = new TestDatabase();
        var roomId = await BookRoomAsync(database, ReservationStatus.Confirmed);
        var service = new AvailabilityService(database.Factory);

        Assert.True(await service.IsRoomAvailableAsync(roomId, CheckOut, CheckOut.AddDays(2)));
        Assert.True(await service.IsRoomAvailableAsync(roomId, CheckIn.AddDays(-2), CheckIn));
    }

    [Fact]
    public async Task T6_CancelledReservation_DoesNotBlockTheRoom()
    {
        using var database = new TestDatabase();
        var roomId = await BookRoomAsync(database, ReservationStatus.Cancelled);
        var service = new AvailabilityService(database.Factory);

        Assert.True(await service.IsRoomAvailableAsync(roomId, CheckIn, CheckOut));
    }

    [Fact]
    public async Task T7_RoomOutOfService_IsNotAvailable()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        await using var db = database.CreateContext();
        var room = await db.Rooms.FirstAsync();
        room.Status = RoomStatus.OutOfService;
        await db.SaveChangesAsync();
        var service = new AvailabilityService(database.Factory);

        Assert.False(await service.IsRoomAvailableAsync(room.Id, CheckIn, CheckOut));
        Assert.DoesNotContain(await service.GetAvailableRoomsAsync(room.HotelId, CheckIn, CheckOut), r => r.Id == room.Id);
    }

    [Fact]
    public async Task ModifiedReservation_IsNotBlockedByItsOwnDates()
    {
        using var database = new TestDatabase();
        var roomId = await BookRoomAsync(database, ReservationStatus.Confirmed);
        await using var db = database.CreateContext();
        var reservation = await db.Reservations.SingleAsync(r => r.Reference == "BK-TEST");
        var service = new AvailabilityService(database.Factory);

        Assert.True(await service.IsRoomAvailableAsync(roomId, CheckIn, CheckOut.AddDays(1), reservation.Id));
    }

    private static async Task<int> BookRoomAsync(TestDatabase database, ReservationStatus status)
    {
        await database.SeedAsync();
        await using var db = database.CreateContext();
        var room = await db.Rooms.FirstAsync();

        db.Reservations.Add(new Reservation
        {
            Reference = "BK-TEST",
            CustomerId = (await db.Customers.FirstAsync()).Id,
            BookingDate = CheckIn.AddDays(-10),
            CheckInDate = CheckIn,
            CheckOutDate = CheckOut,
            Adults = 1,
            TotalAmount = 60_000m,
            Status = status,
            Rooms = [new ReservationRoom { RoomId = room.Id, RatePerNight = 20_000m }]
        });
        await db.SaveChangesAsync();
        return room.Id;
    }
}