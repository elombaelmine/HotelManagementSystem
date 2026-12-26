using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Manager;

public sealed class ManagerHotelService(
    IDbContextFactory<ApplicationDbContext> factory, ICurrentUser currentUser, TimeProvider clock)
    : IManagerHotelService
{
    public async Task<IReadOnlyList<HotelOption>> GetMyHotelsAsync()
    {
        var userId = await currentUser.GetUserIdAsync();
        if (userId is null)
        {
            return [];
        }

        await using var db = await factory.CreateDbContextAsync();
        return await db.Hotels.AsNoTracking()
            .Where(h => h.ManagerId == userId)
            .OrderBy(h => h.Name)
            .Select(h => new HotelOption(h.Id, h.Name, h.City))
            .ToListAsync();
    }

    public async Task<HotelProfile?> GetProfileAsync(int hotelId)
    {
        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var hotel = await db.Hotels.AsNoTracking()
            .Include(h => h.HotelAmenities)
            .SingleOrDefaultAsync(h => h.Id == hotelId);
        if (hotel is null)
        {
            return null;
        }

        return new HotelProfile(
            hotel.Id, hotel.Name, hotel.City, hotel.Country, hotel.Address, hotel.PhoneNumber, hotel.Email,
            hotel.Stars, hotel.Description, hotel.Status,
            hotel.PhotoUrls.ToList(),
            hotel.HotelAmenities.Select(l => l.AmenityId).ToList());
    }

    public async Task SaveProfileAsync(int hotelId, HotelProfileInput input)
    {
        await using var db = await factory.CreateDbContextAsync();
        var userId = await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var hotel = await db.Hotels.Include(h => h.HotelAmenities).SingleAsync(h => h.Id == hotelId);

        hotel.Name = input.Name.Trim();
        hotel.City = input.City.Trim();
        hotel.Country = input.Country.Trim();
        hotel.Address = input.Address.Trim();
        hotel.PhoneNumber = input.PhoneNumber.Trim();
        hotel.Email = input.Email.Trim();
        hotel.Stars = input.Stars;
        hotel.Description = input.Description.Trim();
        hotel.PhotoUrls = input.PhotoUrls
            .Select(url => url.Trim())
            .Where(url => url.Length > 0)
            .Distinct()
            .ToList();

        // Amenities: keep the links that are still ticked, add the new ones.
        var wanted = await db.Amenities
            .Where(a => input.AmenityIds.Contains(a.Id))
            .Select(a => a.Id)
            .ToListAsync();
        var removed = hotel.HotelAmenities.Where(l => !wanted.Contains(l.AmenityId)).ToList();
        db.HotelAmenities.RemoveRange(removed);
        var current = hotel.HotelAmenities.Select(l => l.AmenityId).ToHashSet();
        foreach (var amenityId in wanted.Where(id => !current.Contains(id)))
        {
            db.HotelAmenities.Add(new HotelAmenity { HotelId = hotelId, AmenityId = amenityId });
        }

        ManagerScope.Audit(db, clock, userId, "Update hotel profile", nameof(Hotel), hotelId);
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<AmenityOption>> GetAmenitiesAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Amenities.AsNoTracking()
            .OrderBy(a => a.Name)
            .Select(a => new AmenityOption(a.Id, a.Name))
            .ToListAsync();
    }
}
