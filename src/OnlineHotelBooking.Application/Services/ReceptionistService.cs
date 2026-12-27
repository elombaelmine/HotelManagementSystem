using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Application.Reception;
using OnlineHotelBooking.Domain.Enums;
using OnlineHotelBooking.Infrastructure.Data;

using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Application.Reception;
namespace OnlineHotelBooking.Application.Services;

public class ReceptionistService : IReceptionistService
{
    private readonly IDbContextFactory<ApplicationDbContext> _contextFactory;

    public ReceptionistService(
        IDbContextFactory<ApplicationDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    // ==========================================
    // 1. RECEPTIONIST DASHBOARD
    // ==========================================

    public async Task<ReceptionistDashboardDto> GetDashboardAsync(
        string receptionistUserId,
        DateTime date)
    {
        await using var context =
            await _contextFactory.CreateDbContextAsync();

        var receptionist = await context.Receptionists
            .AsNoTracking()
            .Where(r => r.Id == receptionistUserId)
            .Select(r => new
            {
                r.HotelId,
                HotelName = r.Hotel.Name
            })
            .SingleOrDefaultAsync();

        if (receptionist == null)
        {
            throw new InvalidOperationException(
                "Receptionist or assigned hotel was not found.");
        }

        var hotelId = receptionist.HotelId;
        var selectedDate = date.Date;
        var nextDate = selectedDate.AddDays(1);

        var arrivals = await context.Reservations
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Rooms)
                .ThenInclude(rr => rr.Room)
                    .ThenInclude(room => room.RoomType)
            .Include(r => r.Payments)
            .Where(r =>
                r.CheckInDate >= selectedDate &&
                r.CheckInDate < nextDate &&
                (r.Status == ReservationStatus.Pending ||
                 r.Status == ReservationStatus.Confirmed) &&
                r.Rooms.Any(rr => rr.Room.HotelId == hotelId))
            .ToListAsync();

        var departures = await context.Reservations
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Rooms)
                .ThenInclude(rr => rr.Room)
                    .ThenInclude(room => room.RoomType)
            .Include(r => r.Payments)
            .Where(r =>
                r.CheckOutDate >= selectedDate &&
                r.CheckOutDate < nextDate &&
                r.Status == ReservationStatus.CheckedIn &&
                r.Rooms.Any(rr => rr.Room.HotelId == hotelId))
            .ToListAsync();

        var totalRooms = await context.Rooms
            .CountAsync(r => r.HotelId == hotelId);

        var occupiedRooms = await context.Rooms
            .CountAsync(r =>
                r.HotelId == hotelId &&
                r.Status == RoomStatus.Occupied);

        var availableRooms = await context.Rooms
            .CountAsync(r =>
                r.HotelId == hotelId &&
                r.Status == RoomStatus.Available);

        var roomsToClean = await context.Rooms
            .CountAsync(r =>
                r.HotelId == hotelId &&
                r.Status == RoomStatus.Cleaning);

        return new ReceptionistDashboardDto
        {
            HotelName = receptionist.HotelName,

            TotalArrivals = arrivals.Count,
            TotalDepartures = departures.Count,

            TotalRooms = totalRooms,
            OccupiedRooms = occupiedRooms,
            AvailableRooms = availableRooms,
            RoomsToClean = roomsToClean,

            Arrivals = arrivals.Select(MapReservation).ToList(),
            Departures = departures.Select(MapReservation).ToList()
        };
    }

    // ==========================================
    // 2. GET ROOM STATUSES
    // ==========================================

    public async Task<IReadOnlyList<ReceptionistRoomDto>>
        GetRoomStatusesAsync(string receptionistUserId)
    {
        await using var context =
            await _contextFactory.CreateDbContextAsync();

        var hotelId = await context.Receptionists
            .AsNoTracking()
            .Where(r => r.Id == receptionistUserId)
            .Select(r => (int?)r.HotelId)
            .SingleOrDefaultAsync();

        if (hotelId == null)
        {
            throw new InvalidOperationException(
                "Receptionist or assigned hotel was not found.");
        }

        return await context.Rooms
            .AsNoTracking()
            .Where(r => r.HotelId == hotelId.Value)
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.RoomNumber)
            .Select(r => new ReceptionistRoomDto
            {
                RoomId = r.Id,
                RoomNumber = r.RoomNumber,
                Floor = r.Floor,
                RoomType = r.RoomType.Name,
                Status = r.Status.ToString()
            })
            .ToListAsync();
    }

    // ==========================================
    // 3. UPDATE ROOM STATUS
    // ==========================================

    public async Task UpdateRoomStatusAsync(
        string receptionistUserId,
        int roomId,
        RoomStatus newStatus)
    {
        if (!Enum.IsDefined(typeof(RoomStatus), newStatus))
        {
            throw new ArgumentException("Invalid room status.");
        }

        await using var context =
            await _contextFactory.CreateDbContextAsync();

        var hotelId = await context.Receptionists
            .Where(r => r.Id == receptionistUserId)
            .Select(r => (int?)r.HotelId)
            .SingleOrDefaultAsync();

        if (hotelId == null)
        {
            throw new InvalidOperationException(
                "Receptionist or assigned hotel was not found.");
        }

        var room = await context.Rooms
            .SingleOrDefaultAsync(r =>
                r.Id == roomId &&
                r.HotelId == hotelId.Value);

        if (room == null)
        {
            throw new InvalidOperationException(
                "Room not found in your assigned hotel.");
        }

        // Prevent making a room available while a guest is checked in.
        if (newStatus == RoomStatus.Available)
        {
            var hasActiveReservation =
                await context.Reservations.AnyAsync(r =>
                    r.Status == ReservationStatus.CheckedIn &&
                    r.Rooms.Any(rr => rr.RoomId == roomId));

            if (hasActiveReservation)
            {
                throw new InvalidOperationException(
                    "This room belongs to an active reservation. " +
                    "Check out the guest first.");
            }
        }

        room.Status = newStatus;

        await context.SaveChangesAsync();
    }

    // ==========================================
    // 4. FIND RESERVATION BY REFERENCE
    // ==========================================

    public async Task<ReceptionistReservationDto?>
        GetReservationByReferenceAsync(
            string receptionistUserId,
            string reference)
    {
        await using var context =
            await _contextFactory.CreateDbContextAsync();

        var hotelId = await context.Receptionists
            .Where(r => r.Id == receptionistUserId)
            .Select(r => (int?)r.HotelId)
            .SingleOrDefaultAsync();

        if (hotelId == null)
        {
            throw new InvalidOperationException(
                "Receptionist or assigned hotel was not found.");
        }

        var reservation = await context.Reservations
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Rooms)
                .ThenInclude(rr => rr.Room)
                    .ThenInclude(room => room.RoomType)
            .Include(r => r.Payments)
            .Where(r =>
                r.Reference == reference.Trim() &&
                r.Rooms.Any(rr => rr.Room.HotelId == hotelId.Value) &&
                r.Rooms.All(rr => rr.Room.HotelId == hotelId.Value))
            .SingleOrDefaultAsync();

        return reservation == null
            ? null
            : MapReservation(reservation);
    }

    // ==========================================
    // 5. CHECK IN GUEST
    // ==========================================

    public async Task CheckInAsync(
        string receptionistUserId,
        int reservationId)
    {
        await using var context =
            await _contextFactory.CreateDbContextAsync();

        var hotelId = await context.Receptionists
            .Where(r => r.Id == receptionistUserId)
            .Select(r => (int?)r.HotelId)
            .SingleOrDefaultAsync();

        if (hotelId == null)
        {
            throw new InvalidOperationException(
                "Receptionist or assigned hotel was not found.");
        }

        var reservation = await context.Reservations
            .Include(r => r.Rooms)
                .ThenInclude(rr => rr.Room)
            .SingleOrDefaultAsync(r =>
                r.Id == reservationId &&
                r.Rooms.Any(rr => rr.Room.HotelId == hotelId.Value) &&
                r.Rooms.All(rr => rr.Room.HotelId == hotelId.Value));

        if (reservation == null)
        {
            throw new InvalidOperationException(
                "Reservation not found in your assigned hotel.");
        }

        if (reservation.Status != ReservationStatus.Confirmed)
        {
            throw new InvalidOperationException(
                "Only confirmed reservations can be checked in.");
        }

        if (reservation.Rooms.Count == 0)
        {
            throw new InvalidOperationException(
                "This reservation has no assigned rooms.");
        }

        if (reservation.Rooms.Any(
            rr => rr.Room.Status != RoomStatus.Available))
        {
            throw new InvalidOperationException(
                "One or more assigned rooms are not available.");
        }

        reservation.Status = ReservationStatus.CheckedIn;

        foreach (var reservationRoom in reservation.Rooms)
        {
            reservationRoom.Room.Status = RoomStatus.Occupied;
        }

        await context.SaveChangesAsync();
    }

    // ==========================================
    // 6. CHECK OUT GUEST
    // ==========================================

    public async Task CheckOutAsync(
        string receptionistUserId,
        int reservationId)
    {
        await using var context =
            await _contextFactory.CreateDbContextAsync();

        var hotelId = await context.Receptionists
            .Where(r => r.Id == receptionistUserId)
            .Select(r => (int?)r.HotelId)
            .SingleOrDefaultAsync();

        if (hotelId == null)
        {
            throw new InvalidOperationException(
                "Receptionist or assigned hotel was not found.");
        }

        var reservation = await context.Reservations
            .Include(r => r.Rooms)
                .ThenInclude(rr => rr.Room)
            .Include(r => r.Payments)
            .Include(r => r.ServiceConsumptions)
            .SingleOrDefaultAsync(r =>
                r.Id == reservationId &&
                r.Rooms.Any(rr => rr.Room.HotelId == hotelId.Value) &&
                r.Rooms.All(rr => rr.Room.HotelId == hotelId.Value));

        if (reservation == null)
        {
            throw new InvalidOperationException(
                "Reservation not found in your assigned hotel.");
        }

        if (reservation.Status != ReservationStatus.CheckedIn)
        {
            throw new InvalidOperationException(
                "Only checked-in reservations can be checked out.");
        }

        if (reservation.Rooms.Count == 0)
        {
            throw new InvalidOperationException(
                "This reservation has no assigned rooms.");
        }

        if (reservation.Rooms.Any(
            rr => rr.Room.Status != RoomStatus.Occupied))
        {
            throw new InvalidOperationException(
                "One or more assigned rooms are not occupied.");
        }

        var paidAmount = reservation.Payments
            .Where(p => p.Status == PaymentStatus.Successful)
            .Sum(p => p.Amount);

        var serviceCharges = reservation.ServiceConsumptions
            .Sum(s => s.TotalPrice);

        var totalDue = reservation.TotalAmount + serviceCharges;

        var balanceDue = Math.Max(
            0m,
            totalDue - paidAmount);

        if (balanceDue > 0)
        {
            throw new InvalidOperationException(
                $"Checkout cannot be completed. " +
                $"Outstanding balance: {balanceDue:N0}.");
        }

        reservation.Status = ReservationStatus.CheckedOut;

        foreach (var reservationRoom in reservation.Rooms)
        {
            reservationRoom.Room.Status = RoomStatus.Cleaning;
        }

        await context.SaveChangesAsync();
    }
    // ==========================================
    // 8. GET AVAILABLE ROOMS FOR WALK-IN
    // ==========================================

    public async Task<IReadOnlyList<WalkInRoomDto>>
        GetAvailableRoomsForWalkInAsync(
            string receptionistUserId,
            DateTime checkIn,
            DateTime checkOut,
            int guestCount)
    {
        if (checkOut.Date <= checkIn.Date)
            throw new ArgumentException("Check-out must be after check-in.");

        if (guestCount < 1)
            throw new ArgumentException("At least one guest is required.");

        await using var context =
            await _contextFactory.CreateDbContextAsync();

        var hotelId = await context.Receptionists
            .Where(r => r.Id == receptionistUserId)
            .Select(r => (int?)r.HotelId)
            .SingleOrDefaultAsync();

        if (hotelId == null)
            throw new InvalidOperationException("Receptionist not found.");

        return await context.Rooms
            .AsNoTracking()
            .Include(r => r.RoomType)
            .Where(r =>
                r.HotelId == hotelId.Value &&
                r.Status == RoomStatus.Available &&
                r.RoomType.Capacity >= guestCount &&
                !context.ReservationRooms.Any(rr =>
                    rr.RoomId == r.Id &&
                    rr.Reservation.Status != ReservationStatus.Cancelled &&
                    rr.Reservation.Status != ReservationStatus.CheckedOut &&
                    rr.Reservation.CheckInDate < checkOut.Date &&
                    rr.Reservation.CheckOutDate > checkIn.Date))
            .OrderBy(r => r.RoomType.BasePrice)
            .Select(r => new WalkInRoomDto
            {
                RoomId = r.Id,
                RoomNumber = r.RoomNumber,
                RoomType = r.RoomType.Name,
                Floor = r.Floor,
                Capacity = r.RoomType.Capacity,
                PricePerNight = r.RoomType.BasePrice
            })
            .ToListAsync();
    }

    // ==========================================
    // 9. CREATE WALK-IN BOOKING
    // ==========================================

    public async Task<WalkInBookingResult> CreateWalkInBookingAsync(
        string receptionistUserId,
        WalkInBookingRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName) ||
            string.IsNullOrWhiteSpace(request.LastName))
            throw new ArgumentException("Guest name is required.");

        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ArgumentException("Guest email is required.");

        if (request.CheckOutDate.Date <= request.CheckInDate.Date)
            throw new ArgumentException("Invalid stay dates.");

        if (request.CheckInDate.Date < DateTime.Today)
            throw new ArgumentException("Check-in cannot be in the past.");

        if (request.Adults < 1 || request.Children < 0)
            throw new ArgumentException("Invalid guest numbers.");

        await using var context =
            await _contextFactory.CreateDbContextAsync();

        var hotelId = await context.Receptionists
            .Where(r => r.Id == receptionistUserId)
            .Select(r => (int?)r.HotelId)
            .SingleOrDefaultAsync();

        if (hotelId == null)
            throw new InvalidOperationException("Receptionist not found.");

        var room = await context.Rooms
            .Include(r => r.RoomType)
            .SingleOrDefaultAsync(r =>
                r.Id == request.RoomId &&
                r.HotelId == hotelId.Value);

        if (room == null)
            throw new InvalidOperationException("Room not found.");

        if (room.Status != RoomStatus.Available)
            throw new InvalidOperationException("Room is not available.");

        var guestCount = request.Adults + request.Children;

        if (guestCount > room.RoomType.Capacity)
            throw new InvalidOperationException("Room capacity exceeded.");

        var hasConflict = await context.ReservationRooms.AnyAsync(rr =>
            rr.RoomId == room.Id &&
            rr.Reservation.Status != ReservationStatus.Cancelled &&
            rr.Reservation.Status != ReservationStatus.CheckedOut &&
            rr.Reservation.CheckInDate < request.CheckOutDate.Date &&
            rr.Reservation.CheckOutDate > request.CheckInDate.Date);

        if (hasConflict)
            throw new InvalidOperationException(
                "This room already has a reservation for these dates.");

        var email = request.Email.Trim();

        var customer = await context.Customers
            .FirstOrDefaultAsync(c => c.Email == email);

        if (customer == null)
        {
            customer = new Customer
            {
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                Email = email,
                UserName = email,
                PhoneNumber = request.PhoneNumber.Trim(),
                EmailConfirmed = false,
                CreatedAt = DateTime.UtcNow
            };

            context.Customers.Add(customer);
        }

        var nights = (request.CheckOutDate.Date -
                      request.CheckInDate.Date).Days;

        var total = room.RoomType.BasePrice * nights;

        var reservation = new Reservation
        {
            Reference = $"WALK-{Guid.NewGuid():N}"[..17].ToUpperInvariant(),
            Customer = customer,
            BookingDate = DateTime.UtcNow,
            CheckInDate = request.CheckInDate.Date,
            CheckOutDate = request.CheckOutDate.Date,
            Adults = request.Adults,
            Children = request.Children,
            TotalAmount = total,
            Status = ReservationStatus.CheckedIn,
            Rooms = new List<ReservationRoom>
            {
                new ReservationRoom
                {
                    Room = room,
                    RatePerNight = room.RoomType.BasePrice
                }
            }
        };

        room.Status = RoomStatus.Occupied;

        context.Reservations.Add(reservation);

        await context.SaveChangesAsync();

        return new WalkInBookingResult
        {
            ReservationId = reservation.Id,
            Reference = reservation.Reference,
            GuestName = customer.FullName,
            RoomNumber = room.RoomNumber,
            TotalAmount = total
        };
    }

    // ==========================================
    // 10. GET HOTEL SERVICES
    // ==========================================

    public async Task<IReadOnlyList<ReceptionistServiceOptionDto>>
        GetHotelServicesAsync(string receptionistUserId)
    {
        await using var context =
            await _contextFactory.CreateDbContextAsync();

        var hotelId = await context.Receptionists
            .Where(r => r.Id == receptionistUserId)
            .Select(r => (int?)r.HotelId)
            .SingleOrDefaultAsync();

        if (hotelId == null)
            throw new InvalidOperationException("Receptionist not found.");

        return await context.HotelServices
            .AsNoTracking()
            .Where(s => s.HotelId == hotelId.Value && s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new ReceptionistServiceOptionDto
            {
                ServiceId = s.Id,
                Name = s.Name,
                Description = s.Description,
                UnitPrice = s.UnitPrice
            })
            .ToListAsync();
    }

    // ==========================================
    // 11. RECORD SERVICE CONSUMPTION
    // ==========================================

    public async Task RecordServiceConsumptionAsync(
        string receptionistUserId,
        RecordServiceRequest request)
    {
        if (request.Quantity < 1)
            throw new ArgumentException("Quantity must be at least one.");

        if (string.IsNullOrWhiteSpace(request.ReservationReference))
            throw new ArgumentException("Reservation reference is required.");

        await using var context =
            await _contextFactory.CreateDbContextAsync();

        var hotelId = await context.Receptionists
            .Where(r => r.Id == receptionistUserId)
            .Select(r => (int?)r.HotelId)
            .SingleOrDefaultAsync();

        if (hotelId == null)
            throw new InvalidOperationException("Receptionist not found.");

        var reservation = await context.Reservations
            .Include(r => r.Rooms)
            .SingleOrDefaultAsync(r =>
                r.Reference == request.ReservationReference.Trim() &&
                r.Status == ReservationStatus.CheckedIn &&
                r.Rooms.Any(rr => rr.Room.HotelId == hotelId.Value));

        if (reservation == null)
            throw new InvalidOperationException(
                "An active reservation in your hotel was not found.");

        var service = await context.HotelServices
            .SingleOrDefaultAsync(s =>
                s.Id == request.ServiceId &&
                s.HotelId == hotelId.Value &&
                s.IsActive);

        if (service == null)
            throw new InvalidOperationException("Service not found or inactive.");

        context.ServiceConsumptions.Add(new ServiceConsumption
        {
            ReservationId = reservation.Id,
            HotelServiceId = service.Id,
            Quantity = request.Quantity,
            TotalPrice = service.UnitPrice * request.Quantity,
            ConsumptionDate = DateTime.UtcNow
        });

        await context.SaveChangesAsync();
    }

    // ==========================================
    // 7. MAP RESERVATION TO DTO
    // ==========================================

    private static ReceptionistReservationDto MapReservation(
        OnlineHotelBooking.Domain.Entities.Reservation reservation)
    {
        var paidAmount = reservation.Payments
            .Where(p => p.Status == PaymentStatus.Successful)
            .Sum(p => p.Amount);

        var serviceCharges = reservation.ServiceConsumptions
            .Sum(s => s.TotalPrice);

        var balance = Math.Max(
            0m,
            reservation.TotalAmount + serviceCharges - paidAmount);

        return new ReceptionistReservationDto
        {
            ReservationId = reservation.Id,
            Reference = reservation.Reference,

            GuestName = reservation.Customer.FullName,

            CheckInDate = reservation.CheckInDate,
            CheckOutDate = reservation.CheckOutDate,

            RoomNumbers = string.Join(
                ", ",
                reservation.Rooms.Select(rr => rr.Room.RoomNumber)),

            RoomType = string.Join(
                ", ",
                reservation.Rooms
                    .Select(rr => rr.Room.RoomType.Name)
                    .Distinct()),

            Nights = Math.Max(
                0,
                (reservation.CheckOutDate.Date -
                 reservation.CheckInDate.Date).Days),

            BalanceDue = balance,
            Status = reservation.Status.ToString()
        };
    }
}