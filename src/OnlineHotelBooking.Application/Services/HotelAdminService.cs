using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Infrastructure.Data;


namespace OnlineHotelBooking.Application.Services;

public class HotelAdminService(IDbContextFactory<ApplicationDbContext> factory) : IHotelAdminService
{
    public async Task<PagedResult<HotelListItem>> GetHotelsAsync(HotelListQuery query)
    {
        await using var db = await factory.CreateDbContextAsync();

        var hotels = db.Hotels.AsQueryable();

        // 1. Filter
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            hotels = hotels.Where(h =>
                h.Name.Contains(search) ||
                (h.Manager != null && (h.Manager.FirstName + " " + h.Manager.LastName).Contains(search)));
        }

        if (!string.IsNullOrEmpty(query.City))
        {
            hotels = hotels.Where(h => h.City == query.City);
        }

        if (query.Status is not null)
        {
            hotels = hotels.Where(h => h.Status == query.Status);
        }

        // 2. Count, before cutting the list into pages
        var totalCount = await hotels.CountAsync();

        // 3. Sort
        hotels = query.Sort switch
        {
            HotelSort.Rooms => hotels.OrderByDescending(h => h.Rooms.Count).ThenBy(h => h.Name),
            HotelSort.Stars => hotels.OrderByDescending(h => h.Stars).ThenBy(h => h.Name),
            _ => hotels.OrderBy(h => h.Name)
        };

        // 4. Take one page
        var items = await hotels
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(h => new HotelListItem(
                h.Id,
                h.Name,
                h.City,
                h.Stars,
                h.Manager == null ? null : h.Manager.FirstName + " " + h.Manager.LastName,
                h.Rooms.Count,
                h.Status))
            .ToListAsync();

        return new PagedResult<HotelListItem>(items, totalCount, query.Page, query.PageSize);
    }

    public async Task<IReadOnlyList<string>> GetCitiesAsync()
    {
        await using var db = await factory.CreateDbContextAsync();

        return await db.Hotels
            .Select(h => h.City)
            .Distinct()
            .OrderBy(city => city)
            .ToListAsync();
    }

    public async Task<HotelFormOptions> GetFormOptionsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();

        var amenities = await db.Amenities
            .OrderBy(a => a.Name)
            .Select(a => new AmenityOption(a.Id, a.Name))
            .ToListAsync();

        var managers = await db.HotelManagers
            .Where(m => m.Status == UserStatus.Active)
            .OrderBy(m => m.FirstName).ThenBy(m => m.LastName)
            .Select(m => new ManagerOption(m.Id, m.FirstName + " " + m.LastName))
            .ToListAsync();

        return new HotelFormOptions(amenities, managers);
    }

    public async Task<string?> CreateHotelAsync(HotelInput input)
    {
        await using var db = await factory.CreateDbContextAsync();

        var name = input.Name.Trim();
        if (await db.Hotels.AnyAsync(h => h.Name == name))
        {
            return "A hotel with this name already exists.";
        }

        db.Hotels.Add(new Hotel
        {
            Name = name,
            Stars = input.Stars,
            City = input.City.Trim(),
            Country = "Cameroon",
            Address = input.Address.Trim(),
            PhoneNumber = input.PhoneNumber.Trim(),
            Email = input.Email.Trim(),
            Description = input.Description.Trim(),
            ManagerId = string.IsNullOrEmpty(input.ManagerId) ? null : input.ManagerId,
            Status = input.IsActive ? HotelStatus.Active : HotelStatus.Suspended,
            HotelAmenities = input.AmenityIds.Select(id => new HotelAmenity { AmenityId = id }).ToList()
        });
        await db.SaveChangesAsync();

        return null;
    }
}