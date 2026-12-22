namespace OnlineHotelBooking.Domain;

/// <summary>Role names used by ASP.NET Core Identity. Always use these constants, never the raw text.</summary>
public static class Roles
{
    public const string Administrator = "Administrator";
    public const string HotelManager = "HotelManager";
    public const string Receptionist = "Receptionist";
    public const string Customer = "Customer";

    public static readonly string[] All = [Administrator, HotelManager, Receptionist, Customer];
}
