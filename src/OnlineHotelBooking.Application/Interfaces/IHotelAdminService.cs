using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>What the administrator can do with hotels. Rules: FR-07, FR-11, FR-30.</summary>
public interface IHotelAdminService
{
    Task<PagedResult<HotelListItem>> GetHotelsAsync(HotelListQuery query);

    /// <summary>The cities that have a hotel, for the City filter.</summary>
    Task<IReadOnlyList<string>> GetCitiesAsync();

    /// <summary>The amenities and managers to choose from in the hotel form.</summary>
    Task<HotelFormOptions> GetFormOptionsAsync();

    /// <summary>Saves a new hotel. Returns an error message, or null when it worked.</summary>
    Task<string?> CreateHotelAsync(HotelInput input);
}

/// <summary>One row of the hotels table.</summary>
public record HotelListItem(
    int Id,
    string Name,
    string City,
    int Stars,
    string? ManagerName,
    int RoomCount,
    HotelStatus Status);

public record AmenityOption(int Id, string Name);

public record ManagerOption(string Id, string Name);

public record HotelFormOptions(IReadOnlyList<AmenityOption> Amenities, IReadOnlyList<ManagerOption> Managers);

public enum HotelSort { Name, Rooms, Stars }

/// <summary>The choices made in the toolbar. An empty filter means "show everything".</summary>
public class HotelListQuery
{
    public string? Search { get; set; }
    public string? City { get; set; }
    public HotelStatus? Status { get; set; }
    public HotelSort Sort { get; set; } = HotelSort.Name;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 5;
}