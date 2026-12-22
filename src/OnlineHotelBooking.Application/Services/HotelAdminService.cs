using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Services;

public class HotelAdminService(IDbContextFactory<ApplicationDbContext> factory) : IHotelAdminService
{
    public async Task<IReadOnlyList<HotelListItem>> GetHotelsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();

        return await db.Hotels
            .OrderBy(h => h.Name)
            .Select(h => new HotelListItem(
                h.Id,
                h.Name,
                h.City,
                h.Stars,
                h.Manager == null ? null : h.Manager.FirstName + " " + h.Manager.LastName,
                h.Rooms.Count,
                h.Status))
            .ToListAsync();
    }
}