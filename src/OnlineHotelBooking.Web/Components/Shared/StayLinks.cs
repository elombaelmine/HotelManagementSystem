using System.Globalization;
using OnlineHotelBooking.Application.Interfaces;

namespace OnlineHotelBooking.Web.Components.Shared;

/// <summary>The dates and guests travel from page to page in the address, so a page can be refreshed or shared.</summary>
public static class StayLinks
{
    private const string DateFormat = "yyyy-MM-dd";

    public static string Search(string? city, StaySearch stay) =>
        Add($"/hotels?city={Uri.EscapeDataString(city ?? "")}", stay);

    public static string Hotel(int hotelId, StaySearch stay) => Add($"/hotels/{hotelId}?", stay);

    /// <summary>The page of the customer. A visitor is sent to the login page first, then comes back to it.</summary>
    public static string Book(int roomTypeId, StaySearch stay) =>
        Add($"/customer/booking-summary?roomTypeId={roomTypeId}", stay);

    /// <summary>Reads the address. What is missing or wrong gets a normal value: tonight, two adults, one room.</summary>
    public static StaySearch Read(string? checkIn, string? checkOut, string? adults, string? children, string? rooms, DateTime today)
    {
        var start = ReadDate(checkIn) ?? today;
        return new StaySearch
        {
            CheckIn = start,
            CheckOut = ReadDate(checkOut) ?? start.AddDays(1),
            Adults = ReadNumber(adults, 2),
            Children = ReadNumber(children, 0),
            Rooms = ReadNumber(rooms, 1)
        };
    }

    private static string Add(string address, StaySearch stay)
    {
        var separator = address.EndsWith('?') ? "" : "&";
        return $"{address}{separator}checkIn={Write(stay.CheckIn)}&checkOut={Write(stay.CheckOut)}"
            + $"&adults={stay.Adults}&children={stay.Children}&rooms={stay.Rooms}";
    }

    private static string Write(DateTime date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static DateTime? ReadDate(string? text) =>
        DateTime.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            && date.Year is > 2000 and < 2100 ? date : null;

    private static int ReadNumber(string? text, int normal) => int.TryParse(text, out var number) ? number : normal;
}