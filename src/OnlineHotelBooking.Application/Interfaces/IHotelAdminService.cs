using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>What the administrator can do with hotels. Rules: FR-07, FR-11, FR-30.</summary>
public interface IHotelAdminService
{
    Task<IReadOnlyList<HotelListItem>> GetHotelsAsync();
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