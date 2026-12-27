namespace OnlineHotelBooking.Application.Reception;

public class WalkInRoomDto
{
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public int Floor { get; set; }
    public int Capacity { get; set; }
    public decimal PricePerNight { get; set; }
}

public class WalkInBookingRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string IdNumber { get; set; } = string.Empty;

    public DateTime CheckInDate { get; set; } = DateTime.Today;
    public DateTime CheckOutDate { get; set; } = DateTime.Today.AddDays(1);

    public int Adults { get; set; } = 1;
    public int Children { get; set; }

    public int RoomId { get; set; }
}

public class WalkInBookingResult
{
    public int ReservationId { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
}

public class ReceptionistServiceOptionDto
{
    public int ServiceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
}

public class RecordServiceRequest
{
    public string ReservationReference { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public int Quantity { get; set; } = 1;
}