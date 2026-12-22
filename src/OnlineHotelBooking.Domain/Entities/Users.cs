using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Domain.Entities;

/// <summary>
/// Common base of the four kinds of account. All of them are stored in the AspNetUsers table.
/// Create one of the subclasses below, then add the matching role from <see cref="Roles"/>.
/// </summary>
public abstract class ApplicationUser : IdentityUser
{
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    public UserStatus Status { get; set; } = UserStatus.Active;

    public DateTime CreatedAt { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();
}

public class Administrator : ApplicationUser;

public class HotelManager : ApplicationUser
{
    [MaxLength(20)]
    public string EmployeeId { get; set; } = string.Empty;

    public ICollection<Hotel> Hotels { get; set; } = [];
}

public class Receptionist : ApplicationUser
{
    [MaxLength(20)]
    public string EmployeeId { get; set; } = string.Empty;

    public int HotelId { get; set; }
    public Hotel Hotel { get; set; } = null!;
}

public class Customer : ApplicationUser
{
    public ICollection<Reservation> Reservations { get; set; } = [];
    public ICollection<Review> Reviews { get; set; } = [];
}
