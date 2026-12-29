using OnlineHotelBooking.Domain.Enums;

using OnlineHotelBooking.Application.Common;

namespace OnlineHotelBooking.Application.Manager;

/// <summary>Read-only view of the reservations of the assigned hotel. Screen 27, FR-11 and FR-36.</summary>
public interface IManagerReservationService
{
    Task<PagedResult<ManagerReservationRow>> GetPageAsync(int hotelId, ReservationQuery query);

    Task<ManagerReservationDetail?> GetDetailAsync(int hotelId, int reservationId);

    /// <summary>All reservations that match the filters, as CSV text that Excel can open.</summary>
    Task<string> ExportCsvAsync(int hotelId, ReservationQuery query);
}

public enum ReservationSort { CheckIn, CheckOut, Reference, Guest, Total, Status, Booked }

/// <param name="From">First check-in date to include.</param>
/// <param name="To">Last check-in date to include.</param>
public record ReservationQuery(
    DateTime? From = null,
    DateTime? To = null,
    ReservationStatus? Status = null,
    int? RoomTypeId = null,
    string? Search = null,
    ReservationSort Sort = ReservationSort.CheckIn,
    bool Descending = true,
    int Page = 1,
    int PageSize = 10);

public record ManagerReservationRow(
    int Id, string Reference, string GuestName, string Rooms, DateTime CheckIn, DateTime CheckOut,
    int Nights, decimal Total, decimal Paid, ReservationStatus Status);

public record TimelineEvent(string Title, DateTime? Date, string? Detail);

public record DetailRoom(string RoomNumber, string RoomType, decimal RatePerNight);

public record DetailService(string Name, int Quantity, decimal TotalPrice);

public record ManagerReservationDetail(
    int Id, string Reference, string GuestName, string GuestEmail, string GuestPhone,
    DateTime CheckIn, DateTime CheckOut, int Nights, int Adults, int Children,
    decimal Total, decimal Paid, ReservationStatus Status,
    IReadOnlyList<DetailRoom> Rooms, IReadOnlyList<DetailService> Services,
    IReadOnlyList<TimelineEvent> Timeline);
