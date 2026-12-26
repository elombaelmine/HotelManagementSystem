using System.ComponentModel.DataAnnotations;

using OnlineHotelBooking.Application.Common;

namespace OnlineHotelBooking.Application.Manager;

/// <summary>Room types of the assigned hotel. Screen 23, FR-08 and FR-11.</summary>
public interface IRoomTypeService
{
    Task<PagedResult<RoomTypeRow>> GetPageAsync(int hotelId, RoomTypeQuery query);

    /// <summary>Creates the room type when <paramref name="roomTypeId"/> is null, otherwise updates it.</summary>
    Task<int> SaveAsync(int hotelId, int? roomTypeId, RoomTypeInput input);

    /// <summary>Refused while rooms of this type still exist.</summary>
    Task DeleteAsync(int hotelId, int roomTypeId);

    /// <summary>Id and name of every room type, for the drop-down lists of other screens.</summary>
    Task<IReadOnlyList<RoomTypeOption>> GetOptionsAsync(int hotelId);
}

public enum RoomTypeSort { Name, Capacity, Price, Rooms }

public record RoomTypeQuery(
    string? Search = null,
    int? MinCapacity = null,
    RoomTypeSort Sort = RoomTypeSort.Name,
    bool Descending = false,
    int Page = 1,
    int PageSize = 10);

public record RoomTypeRow(
    int Id, string Name, string Description, int Capacity, string BedType,
    IReadOnlyList<string> Equipment, decimal BasePrice, int RoomCount);

public record RoomTypeOption(int Id, string Name);

public class RoomTypeInput
{
    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "The description can have 1000 characters at most.")]
    public string Description { get; set; } = string.Empty;

    [Range(1, 20, ErrorMessage = "Capacity must be between 1 and 20 guests.")]
    public int Capacity { get; set; } = 2;

    [Required(ErrorMessage = "Bed type is required.")]
    [MaxLength(100)]
    public string BedType { get; set; } = string.Empty;

    /// <summary>Items separated by commas, for example "Wi-Fi, Air conditioning, TV".</summary>
    [MaxLength(500, ErrorMessage = "The equipment list can have 500 characters at most.")]
    public string Equipment { get; set; } = string.Empty;

    [Range(0, 100_000_000, ErrorMessage = "Enter a price of 0 or more.")]
    public decimal BasePrice { get; set; }
}
