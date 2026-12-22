using System.ComponentModel.DataAnnotations;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Domain.Entities;

public class Reservation
{
    public int Id { get; set; }

    [MaxLength(30)]
    public string Reference { get; set; } = string.Empty;

    public string CustomerId { get; set; } = string.Empty;
    public Customer Customer { get; set; } = null!;

    public DateTime BookingDate { get; set; }

    /// <summary>Arrival day, without a time.</summary>
    public DateTime CheckInDate { get; set; }

    /// <summary>Departure day, without a time. The night of this day is not included in the stay.</summary>
    public DateTime CheckOutDate { get; set; }

    public int Adults { get; set; }
    public int Children { get; set; }

    public decimal TotalAmount { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

    public ICollection<ReservationRoom> Rooms { get; set; } = [];
    public ICollection<ServiceConsumption> ServiceConsumptions { get; set; } = [];
    public ICollection<Payment> Payments { get; set; } = [];
    public Invoice? Invoice { get; set; }
    public Review? Review { get; set; }
}

/// <summary>One room of a reservation, with the rate agreed at booking time.</summary>
public class ReservationRoom
{
    public int Id { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;

    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;

    public decimal RatePerNight { get; set; }
}

public class ServiceConsumption
{
    public int Id { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;

    public int HotelServiceId { get; set; }
    public HotelService HotelService { get; set; } = null!;

    public int Quantity { get; set; }

    public decimal TotalPrice { get; set; }

    public DateTime ConsumptionDate { get; set; }
}

public class Payment
{
    public int Id { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;

    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; }

    public PaymentMethod Method { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    /// <summary>Simulated reference. Never store a card number or security code (NFR-10).</summary>
    [MaxLength(50)]
    public string TransactionReference { get; set; } = string.Empty;
}

public class Invoice
{
    public int Id { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;

    [MaxLength(30)]
    public string InvoiceNumber { get; set; } = string.Empty;

    public DateTime IssueDate { get; set; }

    public decimal TotalAmount { get; set; }
}

public class Review
{
    public int Id { get; set; }

    public string CustomerId { get; set; } = string.Empty;
    public Customer Customer { get; set; } = null!;

    public int HotelId { get; set; }
    public Hotel Hotel { get; set; } = null!;

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;

    /// <summary>From 1 to 5.</summary>
    public int Rating { get; set; }

    [MaxLength(2000)]
    public string Comment { get; set; } = string.Empty;

    public DateTime ReviewDate { get; set; }
}
