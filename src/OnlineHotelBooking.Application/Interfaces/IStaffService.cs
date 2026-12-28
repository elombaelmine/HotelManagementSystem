using System.ComponentModel.DataAnnotations;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>What the administrator can do with staff accounts. Rules: FR-05, FR-11, FR-31.</summary>
public interface IStaffService
{
    Task<PagedResult<StaffListItem>> GetStaffAsync(StaffListQuery query);

    /// <summary>The hotels to choose from in the filter and in the form.</summary>
    Task<IReadOnlyList<HotelOption>> GetHotelsAsync();

    /// <summary>Creates an account with its role and hotel. Returns an error message, or null when it worked.</summary>
    Task<string?> CreateStaffAsync(StaffInput input);

    /// <summary>Allows or blocks the login of an account. Returns an error message, or null when it worked.</summary>
    /// <param name="currentUserId">The administrator who is logged in: they cannot disable themselves.</param>
    Task<string?> SetActiveAsync(string id, bool isActive, string currentUserId);
}

/// <summary>One row of the staff table.</summary>
public record StaffListItem(string Id, string FullName, string Email, string Role, string HotelNames, UserStatus Status);

public record HotelOption(int Id, string Name);

/// <summary>The choices made in the toolbar. An empty filter means "show everything".</summary>
public class StaffListQuery
{
    public string? Search { get; set; }
    public string? Role { get; set; }
    public int? HotelId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 6;
}

/// <summary>What the administrator types in the staff form, with the rules of each field.</summary>
public class StaffInput
{
    [Required(ErrorMessage = "First name is required")]
    [StringLength(100, ErrorMessage = "Use 100 characters or fewer")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required")]
    [StringLength(100, ErrorMessage = "Use 100 characters or fewer")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Enter a valid email address")]
    [StringLength(256, ErrorMessage = "Use 256 characters or fewer")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone is required")]
    [Phone(ErrorMessage = "Enter a valid phone number")]
    [StringLength(30, ErrorMessage = "Use 30 characters or fewer")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a role")]
    public string Role { get; set; } = string.Empty;

    public int? HotelId { get; set; }

    [Required(ErrorMessage = "Type or generate a password")]
    public string Password { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
