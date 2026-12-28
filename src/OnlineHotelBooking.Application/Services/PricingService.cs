using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Services;

public class PricingService(IDbContextFactory<ApplicationDbContext> factory) : IPricingService
{
    public async Task<decimal> GetRoomSubtotalAsync(int roomTypeId, DateTime checkIn, DateTime checkOut)
    {
        await using var db = await factory.CreateDbContextAsync();
        var roomType = await db.RoomTypes
            .Include(t => t.SeasonalPrices)
            .AsNoTracking()
            .SingleAsync(t => t.Id == roomTypeId);

        return GetSubtotal(roomType, checkIn, checkOut);
    }

    public async Task<StayPrice> CalculateAsync(StayPriceRequest request)
    {
        decimal rooms = 0;
        foreach (var roomTypeId in request.RoomTypeIds)
        {
            rooms += await GetRoomSubtotalAsync(roomTypeId, request.CheckIn, request.CheckOut);
        }

        await using var db = await factory.CreateDbContextAsync();
        var serviceIds = request.ServiceQuantities.Keys.ToList();
        var unitPrices = await db.HotelServices
            .Where(s => serviceIds.Contains(s.Id) && s.IsActive)
            .ToDictionaryAsync(s => s.Id, s => s.UnitPrice);
        var services = unitPrices.Sum(s => s.Value * request.ServiceQuantities[s.Key]);

        // The FCFA has no cents, so the taxes are a whole number.
        var taxRate = (await db.PlatformSettings.SingleAsync()).TaxRate;
        var taxes = Math.Round((rooms + services) * taxRate, 0, MidpointRounding.AwayFromZero);

        var nights = (request.CheckOut.Date - request.CheckIn.Date).Days;
        return new StayPrice(nights, rooms, services, taxes, rooms + services + taxes);
    }

    /// <summary>Adds up the price of each night. The day of departure is not a night.</summary>
    internal static decimal GetSubtotal(RoomType roomType, DateTime checkIn, DateTime checkOut)
    {
        decimal total = 0;
        for (var night = checkIn.Date; night < checkOut.Date; night = night.AddDays(1))
        {
            total += GetNightlyRate(roomType, night);
        }

        return total;
    }

    /// <summary>The seasonal price when a season covers the night, otherwise the base price.</summary>
    private static decimal GetNightlyRate(RoomType roomType, DateTime night)
    {
        var season = roomType.SeasonalPrices.FirstOrDefault(s => s.StartDate <= night && night <= s.EndDate);
        if (season is null)
        {
            return roomType.BasePrice;
        }

        // The weekend nights are Friday and Saturday: the guest does not work the next day.
        var isWeekend = night.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday;
        return isWeekend && season.WeekendPrice is decimal weekendPrice ? weekendPrice : season.Price;
    }
}