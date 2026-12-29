using System.ComponentModel.DataAnnotations;
using OnlineHotelBooking.Domain.Enums;

using OnlineHotelBooking.Application.Common;

namespace OnlineHotelBooking.Application.Manager;

/// <summary>Rooms of the assigned hotel. Screen 24, FR-09 and FR-11.</summary>
public interface IRoomManagementService
{
    Task<PagedResult<RoomRow>> GetPageAsync(int hotelId, RoomQuery query);

    /// <summary>Creates the room when <paramref name="roomId"/> is null, otherwise updates it.</summary>
    Task<int> SaveAsync(int hotelId, int? roomId, RoomInput input);

    /// <summary>Refused when the room already appears in a reservation: put it out of service instead.</summary>
    Task DeleteAsync(int hotelId, int roomId);
}

public enum RoomSort { Number, Floor, Type, Status }

public record RoomQuery(
    string? Search = null,
    int? Floor = null,
    int? RoomTypeId = null,
    RoomStatus? Status = null,
    RoomSort Sort = RoomSort.Number,
    bool Descending = false,
    int Page = 1,
    int PageSize = 10);

public record RoomRow(int Id, string RoomNumber, int Floor, int RoomTypeId, string RoomTypeName, RoomStatus Status);

public class RoomInput
{
    [Required(ErrorMessage = "Room number is required.")]
    [MaxLength(10, ErrorMessage = "The room number can have 10 characters at most.")]
    public string RoomNumber { get; set; } = string.Empty;

    [Range(0, 100, ErrorMessage = "Enter a floor between 0 and 100.")]
    public int Floor { get; set; } = 1;

    [Range(1, int.MaxValue, ErrorMessage = "Choose a room type.")]
    public int RoomTypeId { get; set; }

    public RoomStatus Status { get; set; } = RoomStatus.Available;
}
