using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Domain.Enums;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Services;

public class AvailabilityService(IDbContextFactory<ApplicationDbContext> factory) : IAvailabilityService
{
    public async Task<bool> IsRoomAvailableAsync(int roomId, DateTime checkIn, DateTime checkOut, int? ignoreReservationId = null)
    {
        await using var db = await factory.CreateDbContextAsync();

        return await FreeRooms(db, checkIn, checkOut, ignoreReservationId).AnyAsync(r => r.Id == roomId);
    }

    public async Task<IReadOnlyList<Room>> GetAvailableRoomsAsync(int hotelId, DateTime checkIn, DateTime checkOut)
    {
        await using var db = await factory.CreateDbContextAsync();

        return await FreeRooms(db, checkIn, checkOut)
            .Where(r => r.HotelId == hotelId)
            .Include(r => r.RoomType)
            .OrderBy(r => r.RoomNumber)
            .AsNoTracking()
            .ToListAsync();
    }

    /// <summary>
    /// The only place where the overlap rule is written. The search uses it too.
    /// Two stays overlap when each one starts before the other one ends. A stay can therefore
    /// start on the day the previous guest leaves.
    /// </summary>
    internal static IQueryable<Room> FreeRooms(ApplicationDbContext db, DateTime checkIn, DateTime checkOut,
        int? ignoreReservationId = null)
    {
        return db.Rooms.Where(room =>
            room.Status != RoomStatus.OutOfService &&
            !room.ReservationRooms.Any(booked =>
                booked.Reservation.Status != ReservationStatus.Cancelled &&
                (ignoreReservationId == null || booked.ReservationId != ignoreReservationId) &&
                booked.Reservation.CheckInDate < checkOut.Date &&
                booked.Reservation.CheckOutDate > checkIn.Date));
    }
}