using System.ComponentModel.DataAnnotations;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Domain.Entities;

public class Hotel
{
    public int Id { get; set; }

    public string? ManagerId { get; set; }
    public HotelManager? Manager { get; set; }

    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Address { get; set; } = string.Empty;

    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Country { get; set; } = string.Empty;

    [MaxLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    public int Stars { get; set; }

    public List<string> PhotoUrls { get; set; } = [];

    public HotelStatus Status { get; set; } = HotelStatus.Active;

    public ICollection<RoomType> RoomTypes { get; set; } = [];
    public ICollection<Room> Rooms { get; set; } = [];
    public ICollection<HotelService> Services { get; set; } = [];
    public ICollection<HotelAmenity> HotelAmenities { get; set; } = [];
    public ICollection<Receptionist> Receptionists { get; set; } = [];
    public ICollection<Review> Reviews { get; set; } = [];
}

public class Amenity
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public ICollection<HotelAmenity> HotelAmenities { get; set; } = [];
}

/// <summary>Join table of the many-to-many relationship between hotels and amenities.</summary>
public class HotelAmenity
{
    public int HotelId { get; set; }
    public Hotel Hotel { get; set; } = null!;

    public int AmenityId { get; set; }
    public Amenity Amenity { get; set; } = null!;
}

/// <summary>An extra a hotel sells, such as breakfast, laundry or spa.</summary>
public class HotelService
{
    public int Id { get; set; }

    public int HotelId { get; set; }
    public Hotel Hotel { get; set; } = null!;

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public bool IsActive { get; set; } = true;
}

public class RoomType
{
    public int Id { get; set; }

    public int HotelId { get; set; }
    public Hotel Hotel { get; set; } = null!;

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public int Capacity { get; set; }

    [MaxLength(100)]
    public string BedType { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Equipment { get; set; } = string.Empty;

    /// <summary>Price per night when no seasonal price covers the date.</summary>
    public decimal BasePrice { get; set; }

    public ICollection<Room> Rooms { get; set; } = [];
    public ICollection<SeasonalPrice> SeasonalPrices { get; set; } = [];
}

public class SeasonalPrice
{
    public int Id { get; set; }

    public int RoomTypeId { get; set; }
    public RoomType RoomType { get; set; } = null!;

    /// <summary>First night of the season.</summary>
    public DateTime StartDate { get; set; }

    /// <summary>Last night of the season (included).</summary>
    public DateTime EndDate { get; set; }

    public decimal Price { get; set; }

    /// <summary>Optional weekend price. When empty, <see cref="Price"/> applies every night.</summary>
    public decimal? WeekendPrice { get; set; }
}

public class Room
{
    public int Id { get; set; }

    public int HotelId { get; set; }
    public Hotel Hotel { get; set; } = null!;

    public int RoomTypeId { get; set; }
    public RoomType RoomType { get; set; } = null!;

    [MaxLength(10)]
    public string RoomNumber { get; set; } = string.Empty;

    public int Floor { get; set; }

    public RoomStatus Status { get; set; } = RoomStatus.Available;

    public ICollection<ReservationRoom> ReservationRooms { get; set; } = [];
}
