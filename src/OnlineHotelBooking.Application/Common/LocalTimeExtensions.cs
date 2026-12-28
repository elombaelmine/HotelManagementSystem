namespace OnlineHotelBooking.Application.Common;

/// <summary>The database stores UTC times. People read and choose local dates.</summary>
public static class LocalTimeExtensions
{
    public static DateTime ToLocal(this TimeProvider clock, DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), clock.LocalTimeZone);

    public static DateTime ToUtc(this TimeProvider clock, DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), clock.LocalTimeZone);
}