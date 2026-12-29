using System.ComponentModel.DataAnnotations;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Application.Manager;

/// <summary>The hotels of the logged-in manager and the profile of each one. Screen 22, FR-07.</summary>
public interface IManagerHotelService
{
    /// <summary>The hotels assigned to the logged-in manager.</summary>
    Task<IReadOnlyList<HotelOption>> GetMyHotelsAsync();

    Task<HotelProfile?> GetProfileAsync(int hotelId);

    Task SaveProfileAsync(int hotelId, HotelProfileInput input);

    /// <summary>All amenities of the group, for the checklist.</summary>
    Task<IReadOnlyList<AmenityOption>> GetAmenitiesAsync();
}

public record HotelOption(int Id, string Name, string City);

public record AmenityOption(int Id, string Name);

public record HotelProfile(
    int Id, string Name, string City, string Country, string Address, string PhoneNumber, string Email,
    int Stars, string Description, HotelStatus Status,
    IReadOnlyList<string> PhotoUrls, IReadOnlyList<int> AmenityIds);

/// <summary>What the manager can edit. The status (active or suspended) belongs to the administrator.</summary>
public class HotelProfileInput
{
    [Required(ErrorMessage = "Hotel name is required.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "City is required.")]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Country is required.")]
    [MaxLength(100)]
    public string Country { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required.")]
    [MaxLength(250)]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [RegularExpression(@"^[0-9+()\-\s]{6,30}$", ErrorMessage = "Enter a valid phone number.")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email, such as hotel@example.com.")]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "Choose from 1 to 5 stars.")]
    public int Stars { get; set; } = 3;

    [MaxLength(2000, ErrorMessage = "The description can have 2000 characters at most.")]
    public string Description { get; set; } = string.Empty;

    public List<string> PhotoUrls { get; set; } = [];

    public List<int> AmenityIds { get; set; } = [];
}
