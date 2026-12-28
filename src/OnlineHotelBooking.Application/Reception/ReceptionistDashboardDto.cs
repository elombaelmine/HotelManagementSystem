using System;
using System.Collections.Generic;

namespace OnlineHotelBooking.Application.Reception
{
    public class ReceptionistDashboardDto
    {
        public string HotelName { get; set; } = string.Empty;

        public int TotalArrivals { get; set; }

        public int TotalDepartures { get; set; }

        public int TotalRooms { get; set; }

        public int OccupiedRooms { get; set; }

        public int AvailableRooms { get; set; }

        public int RoomsToClean { get; set; }

        public List<ReceptionistReservationDto> Arrivals { get; set; }
            = new List<ReceptionistReservationDto>();

        public List<ReceptionistReservationDto> Departures { get; set; }
            = new List<ReceptionistReservationDto>();
    }

    public class ReceptionistReservationDto
    {
        public int ReservationId { get; set; }

        public string Reference { get; set; } = string.Empty;

        public string GuestName { get; set; } = string.Empty;

        public DateTime CheckInDate { get; set; }

        public DateTime CheckOutDate { get; set; }

        public string RoomNumbers { get; set; } = string.Empty;

        public string RoomType { get; set; } = string.Empty;

        public int Nights { get; set; }

        public decimal BalanceDue { get; set; }

        public string Status { get; set; } = string.Empty;
    }

    public class ReceptionistRoomDto
    {
        public int RoomId { get; set; }

        public string RoomNumber { get; set; } = string.Empty;

        public int Floor { get; set; }

        public string RoomType { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;
    }
}