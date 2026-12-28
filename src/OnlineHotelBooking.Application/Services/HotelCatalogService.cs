using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Domain.Enums;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Services;

public class HotelCatalogService(IDbContextFactory<ApplicationDbContext> factory) : IHotelCatalogService
{
    public async Task<IReadOnlyList<Destination>> GetDestinationsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        var hotels = await ActiveHotels(db)
            .Include(h => h.RoomTypes)
            .OrderBy(h => h.Name)
            .ToListAsync();

        return hotels
            .GroupBy(h => h.City)
            .Select(city => new Destination(
                city.Key,
                city.First().Country,
                city.Count(),
                city.SelectMany(h => h.RoomTypes).Min(t => (decimal?)t.BasePrice),
                city.SelectMany(h => h.PhotoUrls).FirstOrDefault()))
            .OrderBy(d => d.City)
            .ToList();
    }

    public async Task<IReadOnlyList<HotelCard>> GetFeaturedHotelsAsync(int count)
    {
        await using var db = await factory.CreateDbContextAsync();
        var hotels = await LoadCardDataAsync(ActiveHotels(db).Where(h => h.RoomTypes.Any()));

        return hotels
            .Select(h => ToCard(h, h.RoomTypes.Min(t => t.BasePrice), stayPrice: null))
            .OrderByDescending(h => h.Rating ?? 0)
            .ThenByDescending(h => h.Stars)
            .ThenBy(h => h.Name)
            .Take(count)
            .ToList();
    }

    public async Task<SearchOptions> GetSearchOptionsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();

        var cities = await ActiveHotels(db).Select(h => h.City).Distinct().OrderBy(c => c).ToListAsync();
        var amenities = await db.Amenities
            .OrderBy(a => a.Name)
            .Select(a => new AmenityOption(a.Id, a.Name))
            .ToListAsync();
        var roomTypes = await db.RoomTypes
            .Where(t => t.Hotel.Status == HotelStatus.Active)
            .Select(t => t.Name).Distinct().OrderBy(name => name)
            .ToListAsync();

        return new SearchOptions(cities, amenities, roomTypes);
    }

    public async Task<PagedResult<HotelCard>> SearchAsync(HotelSearchQuery query)
    {
        await using var db = await factory.CreateDbContextAsync();
        var stay = query.Stay;

        // 1. The filters that the database can do
        var hotels = ActiveHotels(db);
        if (!string.IsNullOrEmpty(query.City))
        {
            hotels = hotels.Where(h => h.City == query.City);
        }

        if (query.Stars.Count > 0)
        {
            hotels = hotels.Where(h => query.Stars.Contains(h.Stars));
        }

        foreach (var amenityId in query.AmenityIds)
        {
            hotels = hotels.Where(h => h.HotelAmenities.Any(a => a.AmenityId == amenityId));
        }

        var found = await LoadCardDataAsync(hotels);
        var freeRooms = await CountFreeRoomsAsync(db, stay);

        // 2. The price depends on the season of each night, so it is calculated here
        var cards = new List<HotelCard>();
        foreach (var hotel in found)
        {
            var cheapest = hotel.RoomTypes
                .Where(t => string.IsNullOrEmpty(query.RoomType) || t.Name == query.RoomType)
                .Where(t => GetStatus(t, stay, freeRooms) == RoomOfferStatus.Available)
                .Select(t => (decimal?)PricingService.GetSubtotal(t, stay.CheckIn, stay.CheckOut))
                .Min();

            // No suitable room is free, so the hotel is not proposed (FR-15).
            if (cheapest is decimal subtotal)
            {
                cards.Add(ToCard(hotel, subtotal / stay.Nights, subtotal * stay.Rooms));
            }
        }

        var results = cards
            .Where(h => query.MaxPrice is null || h.PricePerNight <= query.MaxPrice)
            .Where(h => query.MinRating is null || h.Rating >= query.MinRating);

        // 3. Sort, then take one page
        results = query.Sort switch
        {
            SearchSort.PriceHighToLow => results.OrderByDescending(h => h.PricePerNight).ThenBy(h => h.Name),
            SearchSort.Stars => results.OrderByDescending(h => h.Stars).ThenBy(h => h.Name),
            SearchSort.Rating => results.OrderByDescending(h => h.Rating ?? 0).ThenBy(h => h.Name),
            _ => results.OrderBy(h => h.PricePerNight).ThenBy(h => h.Name)
        };

        var all = results.ToList();
        var page = all.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();
        return new PagedResult<HotelCard>(page, all.Count, query.Page, query.PageSize);
    }

    public async Task<HotelView?> GetHotelAsync(int hotelId, StaySearch stay)
    {
        await using var db = await factory.CreateDbContextAsync();
        var hotel = await ActiveHotels(db)
            .Include(h => h.HotelAmenities).ThenInclude(a => a.Amenity)
            .Include(h => h.Services.Where(s => s.IsActive))
            .Include(h => h.RoomTypes).ThenInclude(t => t.SeasonalPrices)
            .Include(h => h.Reviews).ThenInclude(r => r.Customer)
            .AsSplitQuery()
            .FirstOrDefaultAsync(h => h.Id == hotelId);
        if (hotel is null)
        {
            return null;
        }

        var freeRooms = await CountFreeRoomsAsync(db, stay);

        return new HotelView(
            hotel.Id,
            hotel.Name,
            hotel.City,
            hotel.Country,
            hotel.Address,
            hotel.Description,
            hotel.Stars,
            hotel.PhotoUrls,
            hotel.HotelAmenities.Select(a => a.Amenity.Name).Order().ToList(),
            hotel.Services.OrderBy(s => s.Name).Select(s => new ServiceItem(s.Name, s.Description, s.UnitPrice)).ToList(),
            hotel.RoomTypes.OrderBy(t => t.BasePrice).Select(t => ToOffer(t, stay, freeRooms)).ToList(),
            hotel.Reviews.OrderByDescending(r => r.ReviewDate).Select(ToReviewItem).ToList());
    }

    public async Task<IReadOnlyList<HotelContact>> GetContactsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();

        return await ActiveHotels(db)
            .OrderBy(h => h.City).ThenBy(h => h.Name)
            .Select(h => new HotelContact(h.Name, h.City, h.Address, h.PhoneNumber, h.Email))
            .ToListAsync();
    }

    /// <summary>A visitor never sees a suspended hotel.</summary>
    private static IQueryable<Hotel> ActiveHotels(ApplicationDbContext db) =>
        db.Hotels.AsNoTracking().Where(h => h.Status == HotelStatus.Active);

    private static Task<List<Hotel>> LoadCardDataAsync(IQueryable<Hotel> hotels) => hotels
        .Include(h => h.HotelAmenities).ThenInclude(a => a.Amenity)
        .Include(h => h.RoomTypes).ThenInclude(t => t.SeasonalPrices)
        .Include(h => h.Reviews)
        .AsSplitQuery()
        .ToListAsync();

    /// <summary>The number of free rooms of each room type. A type without a free room is not in the list.</summary>
    private static Task<Dictionary<int, int>> CountFreeRoomsAsync(ApplicationDbContext db, StaySearch stay) =>
        AvailabilityService.FreeRooms(db, stay.CheckIn, stay.CheckOut)
            .GroupBy(r => r.RoomTypeId)
            .Select(g => new { RoomTypeId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.RoomTypeId, g => g.Count);

    /// <summary>The rooms of one booking are all of the same type, and together they must hold all the guests (BR-02).</summary>
    private static RoomOfferStatus GetStatus(RoomType type, StaySearch stay, Dictionary<int, int> freeRooms)
    {
        if (type.Capacity * stay.Rooms < stay.Guests)
        {
            return RoomOfferStatus.TooSmall;
        }

        return freeRooms.GetValueOrDefault(type.Id) >= stay.Rooms ? RoomOfferStatus.Available : RoomOfferStatus.SoldOut;
    }

    private static HotelCard ToCard(Hotel hotel, decimal pricePerNight, decimal? stayPrice) => new(
        hotel.Id,
        hotel.Name,
        hotel.City,
        hotel.Address,
        hotel.Stars,
        hotel.PhotoUrls.FirstOrDefault(),
        hotel.HotelAmenities.Select(a => a.Amenity.Name).Order().ToList(),
        hotel.Reviews.Count == 0 ? null : hotel.Reviews.Average(r => r.Rating),
        hotel.Reviews.Count,
        pricePerNight,
        stayPrice);

    private static RoomOffer ToOffer(RoomType type, StaySearch stay, Dictionary<int, int> freeRooms)
    {
        var subtotal = PricingService.GetSubtotal(type, stay.CheckIn, stay.CheckOut);

        return new RoomOffer(
            type.Id,
            type.Name,
            type.Description,
            type.Capacity,
            type.BedType,
            type.Equipment.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            type.BasePrice,
            subtotal / stay.Nights,
            subtotal * stay.Rooms,
            GetStatus(type, stay, freeRooms),
            type.SeasonalPrices
                .OrderBy(s => s.StartDate)
                .Select(s => new SeasonItem(s.StartDate, s.EndDate, s.Price, s.WeekendPrice))
                .ToList());
    }

    private static ReviewItem ToReviewItem(Review review)
    {
        var customer = review.Customer;
        var name = customer.LastName.Length == 0 ? customer.FirstName : $"{customer.FirstName} {customer.LastName[0]}.";
        return new ReviewItem(name, review.Rating, review.Comment, review.ReviewDate);
    }
}