using OnlineHotelBooking.Domain.Entities;

namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>
/// Works out the fee for cancelling a reservation, from the platform settings.
/// Rules: BR-04. Tests: T10, T11.
/// </summary>
public interface ICancellationPolicy
{
    /// <summary>Zero before the free-cancellation deadline, the configured share of the total after it.</summary>
    Task<decimal> GetFeeAsync(Reservation reservation, DateTime cancelledAt);
}
