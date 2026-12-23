using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>Occupancy, revenue, bookings and cancellations per hotel. Rules: FR-06, FR-32.</summary>
public interface IReportService
{
    Task<GroupReport> GetReportAsync(ReportQuery query);

    /// <summary>Every hotel, for the filters.</summary>
    Task<IReadOnlyList<ReportHotel>> GetHotelsAsync();

    /// <summary>The hotel comparison as a CSV file.</summary>
    Task<byte[]> ExportAsync(ReportQuery query);
}

public record ReportHotel(int Id, string Name, string City);

public class ReportQuery
{
    private const int MaxDays = 3 * 366;

    public DateTime From { get; set; }

    /// <summary>The last day, included.</summary>
    public DateTime To { get; set; }

    public int? HotelId { get; set; }
    public string? City { get; set; }

    /// <summary>What is wrong with the dates, or null when they are fine.</summary>
    public string? GetError()
    {
        if (From > To)
        {
            return "The start date must be before the end date.";
        }

        return (To - From).TotalDays > MaxDays ? "Choose a period of three years or less." : null;
    }
}

/// <summary>The figures of one hotel in one month of the period.</summary>
/// <param name="BookedNights">Occupied rooms, added up over the days of the month.</param>
/// <param name="AvailableNights">Rooms of the hotel multiplied by the days of the month.</param>
public record HotelMonth(DateTime Month, decimal Revenue, int Bookings, int BookedNights, int AvailableNights);

/// <summary>The figures of one hotel over the whole period.</summary>
public record HotelReport(
    int Id,
    string Name,
    string City,
    HotelStatus Status,
    int Rooms,
    int Cancellations,
    decimal AverageRate,
    double? Rating,
    IReadOnlyList<HotelMonth> Months)
{
    public decimal Revenue => Months.Sum(m => m.Revenue);
    public int Bookings => Months.Sum(m => m.Bookings);
    public decimal Occupancy => OccupancyOf(Months);

    /// <summary>Occupied rooms divided by available rooms, between 0 and 1.</summary>
    public static decimal OccupancyOf(IEnumerable<HotelMonth> months)
    {
        var list = months.ToList();
        var available = list.Sum(m => m.AvailableNights);
        return available == 0 ? 0 : (decimal)list.Sum(m => m.BookedNights) / available;
    }
}

/// <summary>The figures of all the chosen hotels together.</summary>
public record GroupReport(IReadOnlyList<DateTime> Months, IReadOnlyList<HotelReport> Hotels, int NewCustomers, double? Rating)
{
    public int ActiveHotels => Hotels.Count(h => h.Status == HotelStatus.Active);
    public decimal Revenue => Hotels.Sum(h => h.Revenue);
    public int Bookings => Hotels.Sum(h => h.Bookings);
    public int Cancellations => Hotels.Sum(h => h.Cancellations);
    public decimal CancellationRate => Bookings == 0 ? 0 : (decimal)Cancellations / Bookings;
    public decimal Occupancy => HotelReport.OccupancyOf(Hotels.SelectMany(h => h.Months));
}