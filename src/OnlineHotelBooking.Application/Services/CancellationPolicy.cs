using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Services;

public class CancellationPolicy(IDbContextFactory<ApplicationDbContext> factory) : ICancellationPolicy
{
    public async Task<decimal> GetFeeAsync(Reservation reservation, DateTime cancelledAt)
    {
        await using var db = await factory.CreateDbContextAsync();
        var settings = await db.PlatformSettings.SingleAsync();

        // Example: check-in on the 20th at midnight and 48 hours give a deadline on the 18th at midnight.
        var deadline = reservation.CheckInDate.Date.AddHours(-settings.FreeCancellationHours);
        if (cancelledAt <= deadline)
        {
            return 0;
        }

        // The FCFA has no cents, so the fee is a whole number.
        return Math.Round(reservation.TotalAmount * settings.CancelFeeRate, 0, MidpointRounding.AwayFromZero);
    }
}