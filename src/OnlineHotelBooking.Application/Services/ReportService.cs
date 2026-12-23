using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Enums;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Services;

public class ReportService(IDbContextFactory<ApplicationDbContext> factory, TimeProvider clock) : IReportService
{
    public async Task<IReadOnlyList<ReportHotel>> GetHotelsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();

        return await db.Hotels
            .OrderBy(h => h.Id)
            .Select(h => new ReportHotel(h.Id, h.Name, h.City))
            .ToListAsync();
    }

    public async Task<GroupReport> GetReportAsync(ReportQuery query)
    {
        await using var db = await factory.CreateDbContextAsync();

        // The period goes from the first day to the day after the last one, which is not included.
        var from = query.From.Date;
        var to = query.To.Date.AddDays(1);
        var fromUtc = clock.ToUtc(from);
        var toUtc = clock.ToUtc(to);

        // 1. Load what happened in the period, only for the chosen hotels
        var chosenHotels = db.Hotels.Where(h =>
            (query.HotelId == null || h.Id == query.HotelId) &&
            (string.IsNullOrEmpty(query.City) || h.City == query.City));

        var hotels = await chosenHotels
            .OrderBy(h => h.Id)
            .Select(h => new { h.Id, h.Name, h.City, h.Status, Rooms = h.Rooms.Count })
            .ToListAsync();
        var hotelIds = hotels.Select(h => h.Id).ToList();

        // Pending and cancelled reservations do not occupy a room.
        var stays = await db.ReservationRooms
            .Where(r => hotelIds.Contains(r.Room.HotelId)
                && r.Reservation.CheckInDate < to
                && r.Reservation.CheckOutDate > from
                && (r.Reservation.Status == ReservationStatus.Confirmed
                    || r.Reservation.Status == ReservationStatus.CheckedIn
                    || r.Reservation.Status == ReservationStatus.CheckedOut))
            .Select(r => new { r.Room.HotelId, r.Reservation.CheckInDate, r.Reservation.CheckOutDate, r.RatePerNight })
            .ToListAsync();

        // All the rooms of a reservation are in the same hotel, so the first room gives the hotel.
        var bookings = await db.Reservations
            .Where(r => r.BookingDate >= fromUtc && r.BookingDate < toUtc)
            .Select(r => new { HotelId = r.Rooms.Select(x => x.Room.HotelId).FirstOrDefault(), r.BookingDate, r.Status })
            .ToListAsync();

        var payments = await db.Payments
            .Where(p => p.Status == PaymentStatus.Successful && p.PaymentDate >= fromUtc && p.PaymentDate < toUtc)
            .Select(p => new { HotelId = p.Reservation.Rooms.Select(x => x.Room.HotelId).FirstOrDefault(), p.PaymentDate, p.Amount })
            .ToListAsync();

        var reviews = await db.Reviews
            .Where(r => hotelIds.Contains(r.HotelId) && r.ReviewDate >= fromUtc && r.ReviewDate < toUtc)
            .Select(r => new { r.HotelId, r.Rating })
            .ToListAsync();

        var newCustomers = await db.Customers.CountAsync(c => c.CreatedAt >= fromUtc && c.CreatedAt < toUtc);

        // 2. Calculate the figures of each hotel, month by month
        var months = GetMonths(from, to);
        var reports = new List<HotelReport>();
        foreach (var hotel in hotels)
        {
            var hotelStays = stays.Where(s => s.HotelId == hotel.Id).ToList();
            var hotelBookings = bookings.Where(b => b.HotelId == hotel.Id).ToList();
            var hotelPayments = payments.Where(p => p.HotelId == hotel.Id).ToList();
            var hotelRatings = reviews.Where(r => r.HotelId == hotel.Id).Select(r => r.Rating).ToList();

            var hotelMonths = months.Select(month =>
            {
                // The first and the last month can be incomplete.
                var start = month < from ? from : month;
                var end = month.AddMonths(1) > to ? to : month.AddMonths(1);

                return new HotelMonth(
                    month,
                    hotelPayments.Where(p => IsInMonth(p.PaymentDate, month)).Sum(p => p.Amount),
                    hotelBookings.Count(b => IsInMonth(b.BookingDate, month)),
                    hotelStays.Sum(s => CountNights(s.CheckInDate, s.CheckOutDate, start, end)),
                    hotel.Rooms * (end - start).Days);
            }).ToList();

            var nights = hotelMonths.Sum(m => m.BookedNights);
            var roomRevenue = hotelStays.Sum(s => s.RatePerNight * CountNights(s.CheckInDate, s.CheckOutDate, from, to));

            reports.Add(new HotelReport(
                hotel.Id,
                hotel.Name,
                hotel.City,
                hotel.Status,
                hotel.Rooms,
                hotelBookings.Count(b => b.Status == ReservationStatus.Cancelled),
                nights == 0 ? 0 : roomRevenue / nights,
                hotelRatings.Count == 0 ? null : hotelRatings.Average(),
                hotelMonths));
        }

        return new GroupReport(months, reports, newCustomers, reviews.Count == 0 ? null : reviews.Average(r => r.Rating));
    }

    public async Task<byte[]> ExportAsync(ReportQuery query)
    {
        var report = await GetReportAsync(query);

        List<object?[]> rows =
        [
            ["Hotel", "City", "Rooms", "Occupancy %", "Revenue (FCFA)", "Average rate (FCFA)", "Bookings", "Cancellations", "Rating / 5"]
        ];
        rows.AddRange(report.Hotels.Select(h => new object?[]
        {
            h.Name, h.City, h.Rooms, Math.Round(h.Occupancy * 100, 1), Math.Round(h.Revenue), Math.Round(h.AverageRate),
            h.Bookings, h.Cancellations, h.Rating is double rating ? Math.Round(rating, 1) : null
        }));
        return Csv.Create(rows);
    }

    /// <summary>The nights of a stay that fall inside the period. The day of departure is not a night.</summary>
    private static int CountNights(DateTime checkIn, DateTime checkOut, DateTime from, DateTime to)
    {
        var start = checkIn > from ? checkIn : from;
        var end = checkOut < to ? checkOut : to;
        return Math.Max(0, (end - start).Days);
    }

    private bool IsInMonth(DateTime utc, DateTime month)
    {
        var local = clock.ToLocal(utc);
        return local.Year == month.Year && local.Month == month.Month;
    }

    /// <summary>The first day of every month of the period.</summary>
    private static List<DateTime> GetMonths(DateTime from, DateTime to)
    {
        var months = new List<DateTime>();
        for (var month = new DateTime(from.Year, from.Month, 1); month < to; month = month.AddMonths(1))
        {
            months.Add(month);
        }

        return months;
    }
}