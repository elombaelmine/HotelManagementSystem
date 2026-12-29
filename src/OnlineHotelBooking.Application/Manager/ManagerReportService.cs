using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Enums;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Manager;

public sealed class ManagerReportService(
    IDbContextFactory<ApplicationDbContext> factory, ICurrentUser currentUser)
    : IManagerReportService
{
    private sealed record StayLine(int ReservationId, DateTime CheckIn, DateTime CheckOut, decimal Rate, string RoomType);

    private sealed record ServiceLine(DateTime Date, decimal Total);

    private sealed record Bucket(string Label, DateTime From, DateTime To);

    public async Task<HotelReport> GetReportAsync(int hotelId, ReportRequest request)
    {
        var from = request.From.Date;
        var to = request.To.Date;
        if (to < from)
        {
            throw new ManagerRuleException("The end date must not be before the start date.");
        }

        if ((to - from).TotalDays > 731)
        {
            throw new ManagerRuleException("Choose a period of two years at most.");
        }

        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var typeId = request.RoomTypeId;
        var toExclusive = to.AddDays(1);

        var roomCount = await db.Rooms.CountAsync(r =>
            r.HotelId == hotelId && (typeId == null || r.RoomTypeId == typeId));

        // Sold nights: Confirmed, Checked-in and Checked-out reservations that touch the period.
        var lines = await db.ReservationRooms.AsNoTracking()
            .Where(l => l.Room.HotelId == hotelId
                        && (typeId == null || l.Room.RoomTypeId == typeId)
                        && l.Reservation.Status != ReservationStatus.Cancelled
                        && l.Reservation.Status != ReservationStatus.Pending
                        && l.Reservation.CheckInDate < toExclusive
                        && l.Reservation.CheckOutDate > from)
            .Select(l => new StayLine(l.ReservationId, l.Reservation.CheckInDate, l.Reservation.CheckOutDate,
                l.RatePerNight, l.Room.RoomType.Name))
            .ToListAsync();

        var reservations = await db.Reservations.AsNoTracking()
            .Where(r => r.CheckInDate >= from && r.CheckInDate <= to
                        && r.Rooms.Any(l => l.Room.HotelId == hotelId && (typeId == null || l.Room.RoomTypeId == typeId)))
            .Select(r => new { r.Id, r.Status, r.CheckInDate })
            .ToListAsync();

        var services = await db.ServiceConsumptions.AsNoTracking()
            .Where(c => c.ConsumptionDate >= from && c.ConsumptionDate < toExclusive
                        && c.Reservation.Status != ReservationStatus.Cancelled
                        && c.Reservation.Status != ReservationStatus.Pending
                        && c.Reservation.Rooms.Any(l => l.Room.HotelId == hotelId && (typeId == null || l.Room.RoomTypeId == typeId)))
            .Select(c => new ServiceLine(c.ConsumptionDate, c.TotalPrice))
            .ToListAsync();

        var granularity = Resolve(request.Granularity, from, to);
        var rows = BuildBuckets(from, to, granularity)
            .Select(b => BuildRow(b, roomCount, lines, services,
                reservations.Where(r => r.Status == ReservationStatus.Cancelled
                                        && r.CheckInDate >= b.From && r.CheckInDate <= b.To).Count()))
            .ToList();

        var totalRow = BuildRow(new Bucket("Total", from, to), roomCount, lines, services,
            reservations.Count(r => r.Status == ReservationStatus.Cancelled));

        var roomRevenue = lines.Sum(l => l.Rate * Overlap(l.CheckIn, l.CheckOut, from, toExclusive));
        var nightsSold = totalRow.NightsSold;
        var bookings = reservations.Count(r => r.Status != ReservationStatus.Cancelled);
        var cancellations = totalRow.Cancellations;
        var allReservations = reservations.Count;

        var kpis = new ReportKpis(
            totalRow.OccupancyRate,
            totalRow.Revenue,
            nightsSold == 0 ? 0 : roomRevenue / nightsSold,
            nightsSold,
            bookings,
            cancellations,
            allReservations == 0 ? 0 : cancellations * 100.0 / allReservations);

        var shares = lines
            .GroupBy(l => l.RoomType)
            .Select(g => new RoomTypeShare(
                g.Key,
                g.Sum(l => Overlap(l.CheckIn, l.CheckOut, from, toExclusive)),
                g.Select(l => l.ReservationId).Distinct().Count(),
                g.Sum(l => l.Rate * Overlap(l.CheckIn, l.CheckOut, from, toExclusive))))
            .OrderByDescending(s => s.NightsSold)
            .ThenBy(s => s.RoomType)
            .ToList();

        return new HotelReport(from, to, granularity, kpis, rows, shares);
    }

    public async Task<string> ExportCsvAsync(int hotelId, ReportRequest request)
    {
        var report = await GetReportAsync(hotelId, request);
        var inv = CultureInfo.InvariantCulture;

        var csv = new StringBuilder();
        csv.AppendLine($"Report,{report.From:yyyy-MM-dd},{report.To:yyyy-MM-dd}");
        csv.AppendLine($"Occupancy rate (%),{report.Kpis.OccupancyRate.ToString("0.0", inv)}");
        csv.AppendLine($"Revenue (FCFA),{report.Kpis.Revenue.ToString("0.##", inv)}");
        csv.AppendLine($"Average daily rate (FCFA),{report.Kpis.AverageDailyRate.ToString("0.##", inv)}");
        csv.AppendLine($"Nights sold,{report.Kpis.NightsSold}");
        csv.AppendLine($"Bookings,{report.Kpis.Bookings}");
        csv.AppendLine($"Cancellations,{report.Kpis.Cancellations}");
        csv.AppendLine();
        csv.AppendLine("Period,Nights available,Nights sold,Occupancy (%),Revenue (FCFA),Cancellations,Average rate (FCFA)");
        foreach (var row in report.Rows)
        {
            csv.AppendLine(string.Join(',',
                row.Label, row.AvailableNights, row.NightsSold,
                row.OccupancyRate.ToString("0.0", inv), row.Revenue.ToString("0.##", inv),
                row.Cancellations, row.AverageRate.ToString("0.##", inv)));
        }

        return csv.ToString();
    }

    private static ReportRow BuildRow(Bucket bucket, int roomCount, List<StayLine> lines,
        List<ServiceLine> services, int cancellations)
    {
        var days = (bucket.To - bucket.From).Days + 1;
        var end = bucket.To.AddDays(1);

        var nightsSold = 0;
        var roomRevenue = 0m;
        foreach (var line in lines)
        {
            var nights = Overlap(line.CheckIn, line.CheckOut, bucket.From, end);
            nightsSold += nights;
            roomRevenue += line.Rate * nights;
        }

        var serviceRevenue = services.Where(s => s.Date >= bucket.From && s.Date < end).Sum(s => s.Total);
        var available = roomCount * days;

        return new ReportRow(
            bucket.Label, bucket.From, bucket.To, available, nightsSold,
            available == 0 ? 0 : nightsSold * 100.0 / available,
            roomRevenue + serviceRevenue,
            cancellations,
            nightsSold == 0 ? 0 : roomRevenue / nightsSold);
    }

    /// <summary>Number of nights shared by a stay [checkIn, checkOut) and a period [from, toExclusive).</summary>
    private static int Overlap(DateTime checkIn, DateTime checkOut, DateTime from, DateTime toExclusive)
    {
        var start = checkIn.Date > from ? checkIn.Date : from;
        var end = checkOut.Date < toExclusive ? checkOut.Date : toExclusive;
        return Math.Max(0, (end - start).Days);
    }

    private static ReportGranularity Resolve(ReportGranularity requested, DateTime from, DateTime to)
    {
        if (requested != ReportGranularity.Auto)
        {
            return requested;
        }

        var days = (to - from).Days + 1;
        return days <= 14 ? ReportGranularity.Day : days <= 92 ? ReportGranularity.Week : ReportGranularity.Month;
    }

    private static List<Bucket> BuildBuckets(DateTime from, DateTime to, ReportGranularity granularity)
    {
        var buckets = new List<Bucket>();
        var cursor = from;
        while (cursor <= to)
        {
            var end = granularity switch
            {
                ReportGranularity.Day => cursor,
                // A week runs from Monday to Sunday.
                ReportGranularity.Week => cursor.AddDays(((int)DayOfWeek.Sunday - (int)cursor.DayOfWeek + 7) % 7),
                _ => new DateTime(cursor.Year, cursor.Month, DateTime.DaysInMonth(cursor.Year, cursor.Month))
            };
            if (end > to)
            {
                end = to;
            }

            buckets.Add(new Bucket(Label(cursor, end, granularity), cursor, end));
            cursor = end.AddDays(1);
        }

        return buckets;
    }

    private static string Label(DateTime from, DateTime to, ReportGranularity granularity)
    {
        var inv = CultureInfo.InvariantCulture;
        return granularity switch
        {
            ReportGranularity.Day => from.ToString("dd MMM", inv),
            ReportGranularity.Week => $"{from.ToString("dd MMM", inv)} - {to.ToString("dd MMM", inv)}",
            _ => from.ToString("MMM yyyy", inv)
        };
    }
}
