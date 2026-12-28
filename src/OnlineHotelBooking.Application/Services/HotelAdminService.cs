using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Domain.Enums;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Services;

public class HotelAdminService(IDbContextFactory<ApplicationDbContext> factory, IAuditService audit) : IHotelAdminService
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
                h.Status,
                h.PhotoUrls))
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

        var hotel = new Hotel { Country = "Cameroon" };
        CopyToHotel(input, hotel);
        db.Hotels.Add(hotel);
        await db.SaveChangesAsync();
        await audit.LogAsync(AuditTypes.Hotel, $"Created {hotel.Name}", hotel.Id);

        return null;
    }

    public async Task<HotelInput?> GetHotelAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();

        return await db.Hotels
            .Where(h => h.Id == id)
            .Select(h => new HotelInput
            {
                Name = h.Name,
                Stars = h.Stars,
                City = h.City,
                Address = h.Address,
                PhoneNumber = h.PhoneNumber,
                Email = h.Email,
                Description = h.Description,
                ManagerId = h.ManagerId,
                IsActive = h.Status == HotelStatus.Active,
                AmenityIds = h.HotelAmenities.Select(a => a.AmenityId).ToList(),
                PhotoUrls = h.PhotoUrls
            })
            .FirstOrDefaultAsync();
    }

    public async Task<string?> UpdateHotelAsync(int id, HotelInput input)
    {
        await using var db = await factory.CreateDbContextAsync();

        var hotel = await db.Hotels
            .Include(h => h.HotelAmenities)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hotel is null)
        {
            return "This hotel no longer exists.";
        }

        // Another hotel must not have this name, but the hotel can keep its own.
        var name = input.Name.Trim();
        if (await db.Hotels.AnyAsync(h => h.Name == name && h.Id != id))
        {
            return "A hotel with this name already exists.";
        }

        CopyToHotel(input, hotel);
        await db.SaveChangesAsync();
        await audit.LogAsync(AuditTypes.Hotel, $"Edited {hotel.Name}", hotel.Id);

        return null;
    }

    public async Task SetActiveAsync(int id, bool isActive)
    {
        await using var db = await factory.CreateDbContextAsync();

        var hotel = await db.Hotels.FindAsync(id);
        if (hotel is not null)
        {
            hotel.Status = isActive ? HotelStatus.Active : HotelStatus.Suspended;
            await db.SaveChangesAsync();
            await audit.LogAsync(AuditTypes.Hotel, $"{(isActive ? "Activated" : "Suspended")} {hotel.Name}", hotel.Id);
        }
    }

    public async Task<string?> DeleteHotelAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();

        var hotel = await db.Hotels.FindAsync(id);
        if (hotel is null)
        {
            return null;
        }

        var isUsed = await db.RoomTypes.AnyAsync(t => t.HotelId == id)
            || await db.Rooms.AnyAsync(r => r.HotelId == id)
            || await db.HotelServices.AnyAsync(s => s.HotelId == id)
            || await db.Receptionists.AnyAsync(r => r.HotelId == id);
        if (isUsed)
        {
            return "This hotel has rooms, services or staff, so it cannot be deleted. Suspend it instead.";
        }

        db.Hotels.Remove(hotel);
        await db.SaveChangesAsync();
        await audit.LogAsync(AuditTypes.Hotel, $"Deleted {hotel.Name}", id);

        return null;
    }

    /// <summary>Copies the form into the hotel. Used to create and to edit.</summary>
    private static void CopyToHotel(HotelInput input, Hotel hotel)
    {
        hotel.Name = input.Name.Trim();
        hotel.Stars = input.Stars;
        hotel.City = input.City.Trim();
        hotel.Address = input.Address.Trim();
        hotel.PhoneNumber = input.PhoneNumber.Trim();
        hotel.Email = input.Email.Trim();
        hotel.Description = input.Description.Trim();
        hotel.ManagerId = string.IsNullOrEmpty(input.ManagerId) ? null : input.ManagerId;
        hotel.Status = input.IsActive ? HotelStatus.Active : HotelStatus.Suspended;
        hotel.PhotoUrls = input.PhotoUrls.ToList();

        // Remove the amenities that were unticked, then add the new ones.
        var removed = hotel.HotelAmenities.Where(a => !input.AmenityIds.Contains(a.AmenityId)).ToList();
        foreach (var amenity in removed)
        {
            hotel.HotelAmenities.Remove(amenity);
        }

        var currentIds = hotel.HotelAmenities.Select(a => a.AmenityId).ToList();
        foreach (var amenityId in input.AmenityIds.Except(currentIds))
        {
            hotel.HotelAmenities.Add(new HotelAmenity { AmenityId = amenityId });
        }
    }
}