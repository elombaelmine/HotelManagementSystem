using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Domain.Enums;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Infrastructure.CustomerBookings;

/// <summary>Short lived, customer scoped booking operations used by the StayEase checkout.</summary>
public sealed class CustomerBookingService(IDbContextFactory<ApplicationDbContext> factory, TimeProvider clock)
{
    public async Task<Customer?> GetCustomerAsync(string userId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Customers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId);
    }

    public async Task<List<Reservation>> GetReservationsAsync(string userId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Reservations.AsNoTracking().Where(x => x.CustomerId == userId)
            .Include(x => x.Rooms).ThenInclude(x => x.Room).ThenInclude(x => x.Hotel)
            .Include(x => x.Rooms).ThenInclude(x => x.Room).ThenInclude(x => x.RoomType)
            .Include(x => x.Payments).Include(x => x.Review)
            .OrderByDescending(x => x.CheckInDate).ToListAsync();
    }

    public async Task<Reservation?> GetReservationAsync(string userId, int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Reservations.Where(x => x.Id == id && x.CustomerId == userId)
            .Include(x => x.Customer).Include(x => x.Rooms).ThenInclude(x => x.Room).ThenInclude(x => x.Hotel)
            .Include(x => x.Rooms).ThenInclude(x => x.Room).ThenInclude(x => x.RoomType)
            .Include(x => x.Payments).Include(x => x.Invoice).SingleOrDefaultAsync();
    }

    public async Task<(bool Ok, string Message)> SaveGuestDetailsAsync(string userId, int id, int adults, int children)
    {
        await using var db = await factory.CreateDbContextAsync();
        var booking = await db.Reservations.Include(x => x.Rooms).ThenInclude(x => x.Room).ThenInclude(x => x.RoomType)
            .SingleOrDefaultAsync(x => x.Id == id && x.CustomerId == userId);
        if (booking is null) return (false, "Booking not found.");
        if (booking.Status != ReservationStatus.Pending) return (false, "This booking can no longer be changed.");
        if (adults < 1 || children < 0) return (false, "Enter a valid guest count.");
        if (adults + children > booking.Rooms.Sum(x => x.Room.RoomType.Capacity)) return (false, "Guest count exceeds room capacity.");
        booking.Adults = adults; booking.Children = children;
        await db.SaveChangesAsync(); return (true, "");
    }

    public async Task<(bool Ok, string Message, Payment? Payment)> PayAsync(string userId, int id, decimal amount)
    {
        await using var db = await factory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var booking = await db.Reservations.Include(x => x.Rooms).ThenInclude(x => x.Room).ThenInclude(x => x.ReservationRooms)
            .Include(x => x.Payments).SingleOrDefaultAsync(x => x.Id == id && x.CustomerId == userId);
        if (booking is null) return (false, "Booking not found.", null);
        if (booking.Status is ReservationStatus.Cancelled or ReservationStatus.CheckedOut or ReservationStatus.CheckedIn)
            return (false, "This reservation cannot be paid.", null);
        foreach (var line in booking.Rooms)
        {
            var conflict = await db.ReservationRooms.AnyAsync(rr => rr.RoomId == line.RoomId && rr.ReservationId != id &&
                rr.Reservation.Status != ReservationStatus.Cancelled && rr.Reservation.CheckInDate < booking.CheckOutDate && rr.Reservation.CheckOutDate > booking.CheckInDate);
            if (conflict) return (false, "Room availability changed. Please contact the hotel.", null);
        }
        var paid = booking.Payments.Where(p => p.Status == PaymentStatus.Successful).Sum(p => p.Amount);
        var due = booking.TotalAmount - paid;
        if (amount <= 0 || amount > due) return (false, "Payment amount is invalid.", null);
        var payment = new Payment { ReservationId = id, Amount = amount, PaymentDate = clock.GetUtcNow().UtcDateTime,
            Method = PaymentMethod.CreditCard, Status = PaymentStatus.Successful, TransactionReference = $"SIM-{Guid.NewGuid():N}"[..20].ToUpperInvariant() };
        db.Payments.Add(payment);
        if (paid + amount >= booking.TotalAmount) booking.Status = ReservationStatus.Confirmed;
        if (booking.Invoice is null) db.Invoices.Add(new Invoice { ReservationId = id, InvoiceNumber = $"INV-{booking.Reference}", IssueDate = clock.GetUtcNow().UtcDateTime, TotalAmount = booking.TotalAmount });
        await db.SaveChangesAsync(); await transaction.CommitAsync(); return (true, "Simulated payment succeeded.", payment);
    }
}
