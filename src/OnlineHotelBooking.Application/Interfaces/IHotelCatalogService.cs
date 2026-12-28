using OnlineHotelBooking.Application.Common;

namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>
/// What a visitor can see without an account. Only active hotels are shown. Rules: FR-12 to FR-16.
/// </summary>
public interface IHotelCatalogService
{
    /// <summary>The cities that have at least one hotel.</summary>
    Task<IReadOnlyList<Destination>> GetDestinationsAsync();

    /// <summary>The best rated hotels, for the home page.</summary>
    Task<IReadOnlyList<HotelCard>> GetFeaturedHotelsAsync(int count);

    /// <summary>The cities, amenities and room types to choose from in the filters.</summary>
    Task<SearchOptions> GetSearchOptionsAsync();

    /// <summary>The hotels with enough free rooms for the stay.</summary>
    Task<PagedResult<HotelCard>> SearchAsync(HotelSearchQuery query);

    /// <summary>One hotel, with the price and the availability of its rooms for the stay. Null when it does not exist.</summary>
    Task<HotelView?> GetHotelAsync(int hotelId, StaySearch stay);

    /// <summary>How to reach each hotel, for the About page.</summary>
    Task<IReadOnlyList<HotelContact>> GetContactsAsync();
}

public record Destination(string City, string Country, int HotelCount, decimal? LowestPrice, string? PhotoUrl);

/// <summary>A hotel in a list.</summary>
/// <param name="Rating">Average from 1 to 5, or null without reviews.</param>
/// <param name="PricePerNight">For one room, before taxes.</param>
/// <param name="StayPrice">For all the rooms and nights of the search, before taxes. Null without a search.</param>
public record HotelCard(
    int Id,
    string Name,
    string City,
    string Address,
    int Stars,
    string? PhotoUrl,
    IReadOnlyList<string> Amenities,
    double? Rating,
    int ReviewCount,
    decimal PricePerNight,
    decimal? StayPrice);

public record SearchOptions(
    IReadOnlyList<string> Cities,
    IReadOnlyList<AmenityOption> Amenities,
    IReadOnlyList<string> RoomTypes);

public enum SearchSort { PriceLowToHigh, PriceHighToLow, Stars, Rating }

/// <summary>The search and its filters. An empty filter means "show everything".</summary>
public class HotelSearchQuery
{
    public StaySearch Stay { get; set; } = new();
    public string? City { get; set; }

    /// <summary>For one room and one night, before taxes.</summary>
    public decimal? MaxPrice { get; set; }

    public HashSet<int> Stars { get; set; } = [];

    /// <summary>The hotel must have all of them.</summary>
    public HashSet<int> AmenityIds { get; set; } = [];

    public string? RoomType { get; set; }
    public int? MinRating { get; set; }
    public SearchSort Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 6;
}

/// <summary>Everything the page of one hotel shows.</summary>
public record HotelView(
    int Id,
    string Name,
    string City,
    string Country,
    string Address,
    string Description,
    int Stars,
    IReadOnlyList<string> PhotoUrls,
    IReadOnlyList<string> Amenities,
    IReadOnlyList<ServiceItem> Services,
    IReadOnlyList<RoomOffer> Rooms,
    IReadOnlyList<ReviewItem> Reviews)
{
    public double? Rating => Reviews.Count == 0 ? null : Reviews.Average(r => r.Rating);
}

public record ServiceItem(string Name, string Description, decimal UnitPrice);

public enum RoomOfferStatus { Available, SoldOut, TooSmall }

/// <summary>A room type of the hotel, for the chosen stay. Prices are before taxes.</summary>
/// <param name="StayPrice">For all the rooms and nights of the search.</param>
public record RoomOffer(
    int RoomTypeId,
    string Name,
    string Description,
    int Capacity,
    string BedType,
    IReadOnlyList<string> Equipment,
    decimal BasePrice,
    decimal PricePerNight,
    decimal StayPrice,
    RoomOfferStatus Status,
    IReadOnlyList<SeasonItem> Seasons);

public record SeasonItem(DateTime StartDate, DateTime EndDate, decimal Price, decimal? WeekendPrice);

/// <param name="GuestName">The first name and one letter only, because everyone can read reviews.</param>
public record ReviewItem(string GuestName, int Rating, string Comment, DateTime Date);

public record HotelContact(string Name, string City, string Address, string PhoneNumber, string Email);