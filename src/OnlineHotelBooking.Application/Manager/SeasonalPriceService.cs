using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Manager;

public sealed class SeasonalPriceService(
    IDbContextFactory<ApplicationDbContext> factory, ICurrentUser currentUser, TimeProvider clock)
    : ISeasonalPriceService
{
    public async Task<IReadOnlyList<SeasonalPriceRow>> GetAllAsync(int hotelId, int? roomTypeId = null)
    {
        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var prices = db.SeasonalPrices.AsNoTracking().Where(p => p.RoomType.HotelId == hotelId);
        if (roomTypeId is { } typeId)
        {
            prices = prices.Where(p => p.RoomTypeId == typeId);
        }

        return await prices
            .OrderBy(p => p.RoomType.Name).ThenBy(p => p.StartDate)
            .Select(p => new SeasonalPriceRow(p.Id, p.RoomTypeId, p.RoomType.Name, p.StartDate, p.EndDate,
                p.Price, p.WeekendPrice, p.RoomType.BasePrice))
            .ToListAsync();
    }

    public async Task SaveAsync(int hotelId, int? seasonalPriceId, SeasonalPriceInput input)
    {
        await using var db = await factory.CreateDbContextAsync();
        var userId = await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var start = input.StartDate.Date;
        var end = input.EndDate.Date;
        if (end < start)
        {
            throw new ManagerRuleException("The end date must not be before the start date.");
        }

        var typeBelongsToHotel = await db.RoomTypes.AnyAsync(t => t.Id == input.RoomTypeId && t.HotelId == hotelId);
        if (!typeBelongsToHotel)
        {
            throw new ManagerRuleException("Choose a room type of this hotel.");
        }

        // Business rule: two periods of the same room type never overlap.
        var clash = await db.SeasonalPrices
            .Where(p => p.RoomTypeId == input.RoomTypeId && p.Id != seasonalPriceId
                        && p.StartDate <= end && p.EndDate >= start)
            .OrderBy(p => p.StartDate)
            .FirstOrDefaultAsync();
        if (clash is not null)
        {
            throw new ManagerRuleException(
                $"This period overlaps an existing price ({clash.StartDate:dd MMM yyyy} to {clash.EndDate:dd MMM yyyy}). Change one of the two periods.");
        }

        SeasonalPrice price;
        if (seasonalPriceId is { } id)
        {
            price = await db.SeasonalPrices.SingleOrDefaultAsync(p => p.Id == id && p.RoomType.HotelId == hotelId)
                ?? throw new ManagerRuleException("This price period no longer exists.");
        }
        else
        {
            price = new SeasonalPrice();
            db.SeasonalPrices.Add(price);
        }

        price.RoomTypeId = input.RoomTypeId;
        price.StartDate = start;
        price.EndDate = end;
        price.Price = input.Price;
        price.WeekendPrice = input.WeekendPrice;

        await db.SaveChangesAsync();

        ManagerScope.Audit(db, clock, userId, seasonalPriceId is null ? "Create seasonal price" : "Update seasonal price",
            nameof(SeasonalPrice), price.Id);
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int hotelId, int seasonalPriceId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var userId = await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var price = await db.SeasonalPrices
                .SingleOrDefaultAsync(p => p.Id == seasonalPriceId && p.RoomType.HotelId == hotelId)
            ?? throw new ManagerRuleException("This price period no longer exists.");

        db.SeasonalPrices.Remove(price);
        ManagerScope.Audit(db, clock, userId, "Delete seasonal price", nameof(SeasonalPrice), seasonalPriceId);
        await db.SaveChangesAsync();
    }

    public async Task<PricePreview> PreviewAsync(int hotelId, int roomTypeId, DateTime checkIn, DateTime checkOut)
    {
        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var start = checkIn.Date;
        var end = checkOut.Date;
        if (end <= start)
        {
            throw new ManagerRuleException("The check-out date must be after the check-in date.");
        }

        if ((end - start).TotalDays > 366)
        {
            throw new ManagerRuleException("Choose a stay of one year at most.");
        }

        var type = await db.RoomTypes.AsNoTracking()
                .SingleOrDefaultAsync(t => t.Id == roomTypeId && t.HotelId == hotelId)
            ?? throw new ManagerRuleException("Choose a room type of this hotel.");

        var periods = await db.SeasonalPrices.AsNoTracking()
            .Where(p => p.RoomTypeId == roomTypeId && p.StartDate < end && p.EndDate >= start)
            .ToListAsync();

        // One line per night sold, from check-in to the night before check-out.
        var details = new List<NightPrice>();
        for (var night = start; night < end; night = night.AddDays(1))
        {
            var period = periods.FirstOrDefault(p => p.StartDate <= night && p.EndDate >= night);
            if (period is null)
            {
                details.Add(new NightPrice(night, type.BasePrice, "Base price"));
                continue;
            }

            var isWeekend = night.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday;
            if (isWeekend && period.WeekendPrice is { } weekendPrice)
            {
                details.Add(new NightPrice(night, weekendPrice, "Weekend price"));
            }
            else
            {
                details.Add(new NightPrice(night, period.Price, "Seasonal price"));
            }
        }

        return new PricePreview(details.Count, details.Sum(d => d.Price), details);
    }
}
