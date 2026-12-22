using OnlineHotelBooking.Domain.Entities;

namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>
/// Tells which rooms are free. Used by the public search, online bookings and walk-ins.
/// Rules: SRS section 7.1 and BR-03. Tests: T4, T5, T6, T7.
/// </summary>
public interface IAvailabilityService
{
    /// <summary>True when the room can be booked for every night from check-in to the night before check-out.</summary>
    /// <param name="ignoreReservationId">When a booking is modified, its own dates must not block it.</param>
    Task<bool> IsRoomAvailableAsync(int roomId, DateTime checkIn, DateTime checkOut, int? ignoreReservationId = null);

    /// <summary>The free rooms of a hotel for a stay, with their room type loaded.</summary>
    Task<IReadOnlyList<Room>> GetAvailableRoomsAsync(int hotelId, DateTime checkIn, DateTime checkOut);
}
