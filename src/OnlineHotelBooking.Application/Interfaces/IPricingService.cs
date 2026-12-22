namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>
/// Calculates what a stay costs. Used by the search, the booking summary and walk-ins.
/// Rules: SRS section 7.2, FR-10 and FR-17. Tests: T8, T9.
/// </summary>
public interface IPricingService
{
    /// <summary>Price of one room for the whole stay, night by night, before taxes.</summary>
    Task<decimal> GetRoomSubtotalAsync(int roomTypeId, DateTime checkIn, DateTime checkOut);

    /// <summary>Full price of a stay: rooms, optional services and taxes.</summary>
    Task<StayPrice> CalculateAsync(StayPriceRequest request);
}

/// <param name="RoomTypeIds">One entry per room. Two double rooms means the same id twice.</param>
/// <param name="ServiceQuantities">Hotel service id and quantity.</param>
public record StayPriceRequest(
    DateTime CheckIn,
    DateTime CheckOut,
    IReadOnlyList<int> RoomTypeIds,
    IReadOnlyDictionary<int, int> ServiceQuantities);

public record StayPrice(int Nights, decimal RoomsSubtotal, decimal ServicesSubtotal, decimal Taxes, decimal Total);
