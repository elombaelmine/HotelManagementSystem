
using OnlineHotelBooking.Application.Reception;


using OnlineHotelBooking.Application.Reception;

using OnlineHotelBooking.Application.Reception;

using OnlineHotelBooking.Application.Reception;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Application.Interfaces;

public interface IReceptionistService
{
    Task<ReceptionistDashboardDto> GetDashboardAsync(
        string receptionistUserId,
        DateTime date);

    Task<IReadOnlyList<ReceptionistRoomDto>> GetRoomStatusesAsync(
        string receptionistUserId);

    Task UpdateRoomStatusAsync(
        string receptionistUserId,
        int roomId,
        RoomStatus newStatus);

    Task<ReceptionistReservationDto?> GetReservationByReferenceAsync(
    string receptionistUserId,
    string reference);

    Task CheckInAsync(
        string receptionistUserId,
        int reservationId);

    Task CheckOutAsync(
        string receptionistUserId,
        int reservationId);

    Task<IReadOnlyList<WalkInRoomDto>> GetAvailableRoomsForWalkInAsync(
        string receptionistUserId,
        DateTime checkIn,
        DateTime checkOut,
        int guestCount);

    Task<WalkInBookingResult> CreateWalkInBookingAsync(
        string receptionistUserId,
        WalkInBookingRequest request);

    Task<IReadOnlyList<ReceptionistServiceOptionDto>> GetHotelServicesAsync(
        string receptionistUserId);

    Task RecordServiceConsumptionAsync(
        string receptionistUserId,
        RecordServiceRequest request);

}
