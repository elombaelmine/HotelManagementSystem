using System.ComponentModel.DataAnnotations;

namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>What the administrator types in the hotel form, with the rules of each field.</summary>
public class HotelInput
{
    [Required(ErrorMessage = "Hotel name is required")]
    [StringLength(150, ErrorMessage = "Use 150 characters or fewer")]
    public string Name { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "Choose from 1 to 5 stars")]
    public int Stars { get; set; }

    [Required(ErrorMessage = "City is required")]
    [StringLength(100, ErrorMessage = "Use 100 characters or fewer")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required")]
    [StringLength(250, ErrorMessage = "Use 250 characters or fewer")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone is required")]
    [Phone(ErrorMessage = "Enter a valid phone number")]
    [StringLength(30, ErrorMessage = "Use 30 characters or fewer")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Enter a valid email address")]
    [StringLength(256, ErrorMessage = "Use 256 characters or fewer")]
    public string Email { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Use 2000 characters or fewer")]
    public string Description { get; set; } = string.Empty;

    public string? ManagerId { get; set; }

    public bool IsActive { get; set; } = true;

    public List<int> AmenityIds { get; set; } = [];

    public List<string> PhotoUrls { get; set; } = [];
}