using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Domain.Enums;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Manager;

public sealed class ManagerReservationService(
    IDbContextFactory<ApplicationDbContext> factory, ICurrentUser currentUser)
    : IManagerReservationService
{
    public async Task<PagedResult<ManagerReservationRow>> GetPageAsync(int hotelId, ReservationQuery query)
    {
        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var reservations = Filter(db, hotelId, query);
        var total = await reservations.CountAsync();
        var (page, size) = ManagerScope.ClampPage(query.Page, query.PageSize, total);

        var rows = await LoadRowsAsync(Sort(reservations, query).Skip((page - 1) * size).Take(size), hotelId);
        return new PagedResult<ManagerReservationRow>(rows, total, page, size);
    }

    public async Task<ManagerReservationDetail?> GetDetailAsync(int hotelId, int reservationId)
    {
        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var reservation = await db.Reservations.AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Rooms).ThenInclude(l => l.Room).ThenInclude(room => room.RoomType)
            .Include(r => r.Payments)
            .Include(r => r.ServiceConsumptions).ThenInclude(c => c.HotelService)
            .SingleOrDefaultAsync(r => r.Id == reservationId && r.Rooms.Any(l => l.Room.HotelId == hotelId));
        if (reservation is null)
        {
            return null;
        }

        var paidPayments = reservation.Payments.Where(p => p.Status == PaymentStatus.Successful).ToList();
        var nights = (reservation.CheckOutDate.Date - reservation.CheckInDate.Date).Days;

        var timeline = new List<TimelineEvent>
        {
            new("Reservation created", reservation.BookingDate, reservation.Reference)
        };
        timeline.AddRange(paidPayments
            .OrderBy(p => p.PaymentDate)
            .Select(p => new TimelineEvent("Payment received", p.PaymentDate,
                $"{p.Amount.ToString("N0", CultureInfo.InvariantCulture)} FCFA, {p.Method}")));
        if (reservation.Status is ReservationStatus.CheckedIn or ReservationStatus.CheckedOut)
        {
            timeline.Add(new TimelineEvent("Checked in", reservation.CheckInDate, null));
        }

        if (reservation.Status == ReservationStatus.CheckedOut)
        {
            timeline.Add(new TimelineEvent("Checked out", reservation.CheckOutDate, null));
        }

        if (reservation.Status == ReservationStatus.Cancelled)
        {
            timeline.Add(new TimelineEvent("Cancelled", null, null));
        }

        return new ManagerReservationDetail(
            reservation.Id, reservation.Reference, reservation.Customer.FullName,
            reservation.Customer.Email ?? string.Empty, reservation.Customer.PhoneNumber ?? string.Empty,
            reservation.CheckInDate, reservation.CheckOutDate, nights, reservation.Adults, reservation.Children,
            reservation.TotalAmount, paidPayments.Sum(p => p.Amount), reservation.Status,
            reservation.Rooms
                .Where(l => l.Room.HotelId == hotelId)
                .Select(l => new DetailRoom(l.Room.RoomNumber, l.Room.RoomType.Name, l.RatePerNight))
                .ToList(),
            reservation.ServiceConsumptions
                .Select(c => new DetailService(c.HotelService.Name, c.Quantity, c.TotalPrice))
                .ToList(),
            timeline);
    }

    public async Task<string> ExportCsvAsync(int hotelId, ReservationQuery query)
    {
        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var rows = await LoadRowsAsync(Sort(Filter(db, hotelId, query), query), hotelId);

        var csv = new StringBuilder();
        csv.AppendLine("Reference,Guest,Rooms,Check-in,Check-out,Nights,Total (FCFA),Paid (FCFA),Status");
        foreach (var row in rows)
        {
            csv.AppendLine(string.Join(',',
                Csv(row.Reference), Csv(row.GuestName), Csv(row.Rooms),
                row.CheckIn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                row.CheckOut.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                row.Nights.ToString(CultureInfo.InvariantCulture),
                row.Total.ToString("0.##", CultureInfo.InvariantCulture),
                row.Paid.ToString("0.##", CultureInfo.InvariantCulture),
                row.Status));
        }

        return csv.ToString();
    }

    /// <summary>The reservations that have at least one room in this hotel, with the screen filters.</summary>
    private static IQueryable<Reservation> Filter(ApplicationDbContext db, int hotelId, ReservationQuery query)
    {
        var reservations = db.Reservations.AsNoTracking()
            .Where(r => r.Rooms.Any(l => l.Room.HotelId == hotelId));

        if (query.From is { } from)
        {
            var fromDate = from.Date;
            reservations = reservations.Where(r => r.CheckInDate >= fromDate);
        }

        if (query.To is { } to)
        {
            var toDate = to.Date;
            reservations = reservations.Where(r => r.CheckInDate <= toDate);
        }

        if (query.Status is { } status)
        {
            reservations = reservations.Where(r => r.Status == status);
        }

        if (query.RoomTypeId is { } typeId)
        {
            reservations = reservations.Where(r =>
                r.Rooms.Any(l => l.Room.HotelId == hotelId && l.Room.RoomTypeId == typeId));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            reservations = reservations.Where(r =>
                r.Reference.ToLower().Contains(search)
                || r.Customer.FirstName.ToLower().Contains(search)
                || r.Customer.LastName.ToLower().Contains(search)
                || (r.Customer.Email != null && r.Customer.Email.ToLower().Contains(search)));
        }

        return reservations;
    }

    private static IOrderedQueryable<Reservation> Sort(IQueryable<Reservation> reservations, ReservationQuery query) =>
        (query.Sort, query.Descending) switch
        {
            (ReservationSort.CheckIn, false) => reservations.OrderBy(r => r.CheckInDate).ThenBy(r => r.Id),
            (ReservationSort.CheckIn, true) => reservations.OrderByDescending(r => r.CheckInDate).ThenByDescending(r => r.Id),
            (ReservationSort.CheckOut, false) => reservations.OrderBy(r => r.CheckOutDate).ThenBy(r => r.Id),
            (ReservationSort.CheckOut, true) => reservations.OrderByDescending(r => r.CheckOutDate).ThenByDescending(r => r.Id),
            (ReservationSort.Reference, false) => reservations.OrderBy(r => r.Reference),
            (ReservationSort.Reference, true) => reservations.OrderByDescending(r => r.Reference),
            (ReservationSort.Guest, false) => reservations.OrderBy(r => r.Customer.LastName).ThenBy(r => r.Customer.FirstName),
            (ReservationSort.Guest, true) => reservations.OrderByDescending(r => r.Customer.LastName).ThenByDescending(r => r.Customer.FirstName),
            (ReservationSort.Total, false) => reservations.OrderBy(r => r.TotalAmount).ThenBy(r => r.Id),
            (ReservationSort.Total, true) => reservations.OrderByDescending(r => r.TotalAmount).ThenByDescending(r => r.Id),
            (ReservationSort.Status, false) => reservations.OrderBy(r => r.Status).ThenBy(r => r.Id),
            (ReservationSort.Status, true) => reservations.OrderByDescending(r => r.Status).ThenByDescending(r => r.Id),
            (ReservationSort.Booked, false) => reservations.OrderBy(r => r.BookingDate).ThenBy(r => r.Id),
            _ => reservations.OrderByDescending(r => r.BookingDate).ThenByDescending(r => r.Id)
        };

    private static async Task<List<ManagerReservationRow>> LoadRowsAsync(IQueryable<Reservation> ordered, int hotelId)
    {
        var raw = await ordered
            .Select(r => new
            {
                r.Id, r.Reference, r.CheckInDate, r.CheckOutDate, r.TotalAmount, r.Status,
                FirstName = r.Customer.FirstName,
                LastName = r.Customer.LastName,
                Rooms = r.Rooms
                    .Where(l => l.Room.HotelId == hotelId)
                    .Select(l => new { l.Room.RoomNumber, TypeName = l.Room.RoomType.Name })
                    .ToList(),
                Payments = r.Payments
                    .Where(p => p.Status == PaymentStatus.Successful)
                    .Select(p => p.Amount)
                    .ToList()
            })
            .ToListAsync();

        return raw
            .Select(r => new ManagerReservationRow(
                r.Id, r.Reference, $"{r.FirstName} {r.LastName}".Trim(),
                string.Join(", ", r.Rooms.Select(x => $"{x.TypeName} {x.RoomNumber}")),
                r.CheckInDate, r.CheckOutDate, (r.CheckOutDate.Date - r.CheckInDate.Date).Days,
                r.TotalAmount, r.Payments.Sum(), r.Status))
            .ToList();
    }

    /// <summary>Quotes a CSV cell, and stops a spreadsheet from running a cell that starts like a formula.</summary>
    private static string Csv(string value)
    {
        if (value.Length > 0 && value[0] is '=' or '+' or '-' or '@')
        {
            value = "'" + value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
