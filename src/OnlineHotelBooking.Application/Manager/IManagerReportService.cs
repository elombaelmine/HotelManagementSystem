namespace OnlineHotelBooking.Application.Manager;

/// <summary>
/// Occupancy, revenue and cancellations of the assigned hotel. Screens 21 and 28b, FR-06, FR-29 and FR-37.
/// Rules: only Confirmed, Checked-in and Checked-out reservations count as sold nights.
/// Revenue is the room rate of each night sold plus the extra services consumed in the period.
/// A cancellation belongs to the period of its check-in date.
/// </summary>
public interface IManagerReportService
{
    Task<HotelReport> GetReportAsync(int hotelId, ReportRequest request);

    /// <summary>The summary and the period table as CSV text that Excel can open.</summary>
    Task<string> ExportCsvAsync(int hotelId, ReportRequest request);
}

public enum ReportGranularity { Auto, Day, Week, Month }

/// <param name="From">First day of the period.</param>
/// <param name="To">Last day of the period (included).</param>
public record ReportRequest(
    DateTime From, DateTime To, int? RoomTypeId = null, ReportGranularity Granularity = ReportGranularity.Auto);

public record ReportKpis(
    double OccupancyRate, decimal Revenue, decimal AverageDailyRate, int NightsSold,
    int Bookings, int Cancellations, double CancellationRate);

public record ReportRow(
    string Label, DateTime From, DateTime To, int AvailableNights, int NightsSold,
    double OccupancyRate, decimal Revenue, int Cancellations, decimal AverageRate);

public record RoomTypeShare(string RoomType, int NightsSold, int Bookings, decimal Revenue);

public record HotelReport(
    DateTime From, DateTime To, ReportGranularity Granularity, ReportKpis Kpis,
    IReadOnlyList<ReportRow> Rows, IReadOnlyList<RoomTypeShare> RoomTypes);
