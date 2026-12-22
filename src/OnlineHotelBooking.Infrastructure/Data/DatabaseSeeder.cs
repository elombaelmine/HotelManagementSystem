using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Domain;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Infrastructure.Data;

/// <summary>
/// Fills an empty database with roles, one test account per role and sample hotels.
/// It can run at every start: what already exists is left alone.
/// </summary>
public class DatabaseSeeder(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    TimeProvider clock)
{
    /// <summary>Password of the demo accounts only. They exist so the lecturer can test each role.</summary>
    public const string DemoPassword = "StayEase#2026";

    private const decimal TaxRate = 0.1925m;

    public async Task SeedRolesAndSettingsAsync()
    {
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole(role)));
            }
        }

        if (!await db.PlatformSettings.AnyAsync())
        {
            db.PlatformSettings.Add(new PlatformSetting
            {
                TaxRate = TaxRate,
                FreeCancellationHours = 48,
                CancelFeeRate = 0.20m
            });
            await db.SaveChangesAsync();
        }
    }

    public async Task SeedDemoDataAsync()
    {
        if (await db.Hotels.AnyAsync())
        {
            return;
        }

        // Everything or nothing: a failure halfway must not leave a half-filled database.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var manager = new HotelManager { FirstName = "Marie", LastName = "Manager", EmployeeId = "EMP-002" };
        var customer = new Customer { FirstName = "Carine", LastName = "Customer" };

        await CreateUserAsync(new Administrator { FirstName = "Alain", LastName = "Admin" }, "admin@stayease.test", Roles.Administrator);
        await CreateUserAsync(manager, "manager@stayease.test", Roles.HotelManager);
        await CreateUserAsync(customer, "customer@stayease.test", Roles.Customer);

        var hotels = CreateHotels(manager);
        db.Hotels.AddRange(hotels);
        await db.SaveChangesAsync();

        // A receptionist needs an existing hotel.
        await CreateUserAsync(
            new Receptionist { FirstName = "Rene", LastName = "Reception", EmployeeId = "EMP-003", HotelId = hotels[0].Id },
            "reception@stayease.test", Roles.Receptionist);

        AddSampleReservations(customer, hotels[0]);
        await db.SaveChangesAsync();

        await transaction.CommitAsync();
    }

    private async Task CreateUserAsync(ApplicationUser user, string email, string role)
    {
        user.UserName = email;
        user.Email = email;
        user.EmailConfirmed = true;
        user.PhoneNumber = "+237 600 000 000";
        user.CreatedAt = clock.GetUtcNow().UtcDateTime;

        EnsureSucceeded(await userManager.CreateAsync(user, DemoPassword));
        EnsureSucceeded(await userManager.AddToRoleAsync(user, role));
    }

    private static List<Hotel> CreateHotels(HotelManager manager)
    {
        var wifi = new Amenity { Name = "Wi-Fi", Description = "Free wireless internet" };
        var pool = new Amenity { Name = "Pool", Description = "Outdoor swimming pool" };
        var parking = new Amenity { Name = "Parking", Description = "Guarded car park" };
        var gym = new Amenity { Name = "Gym", Description = "Fitness room" };
        var airConditioning = new Amenity { Name = "Air conditioning", Description = "In every room" };

        return
        [
            CreateHotel("StayEase Douala", "Douala", "Boulevard de la Liberté, Akwa", 4, manager, 45_000m,
                "A business hotel in the centre of Akwa, close to shops and restaurants.",
                [wifi, pool, parking, airConditioning]),
            CreateHotel("StayEase Yaoundé", "Yaoundé", "Avenue Kennedy, Centre-ville", 5, manager, 60_000m,
                "An elegant hotel in the heart of the capital.",
                [wifi, pool, parking, gym, airConditioning]),
            // No manager yet, so the administrator has a hotel to assign.
            CreateHotel("StayEase Kribi", "Kribi", "Route de la plage", 3, null, 35_000m,
                "A quiet seaside hotel, a short walk from the beach.",
                [wifi, parking])
        ];
    }

    private static Hotel CreateHotel(string name, string city, string address, int stars, HotelManager? manager,
        decimal singlePrice, string description, Amenity[] amenities)
    {
        var hotel = new Hotel
        {
            Name = name,
            City = city,
            Country = "Cameroon",
            Address = address,
            Stars = stars,
            Manager = manager,
            Description = description,
            PhoneNumber = "+237 600 000 000",
            Email = "contact@stayease.test",
            HotelAmenities = amenities.Select(a => new HotelAmenity { Amenity = a }).ToList(),
            Services =
            [
                new HotelService { Name = "Breakfast", Description = "Buffet, per person", UnitPrice = 5_000m },
                new HotelService { Name = "Laundry", Description = "Per bag", UnitPrice = 4_000m },
                new HotelService { Name = "Spa", Description = "One hour", UnitPrice = 15_000m }
            ]
        };

        AddRoomType(hotel, "Single", 1, "1 single bed", singlePrice, floor: 1, rooms: 3);
        AddRoomType(hotel, "Double", 2, "1 queen bed", singlePrice * 1.5m, floor: 2, rooms: 3);
        AddRoomType(hotel, "Suite", 4, "1 king bed and 2 single beds", singlePrice * 3m, floor: 3, rooms: 2);

        return hotel;
    }

    private static void AddRoomType(Hotel hotel, string name, int capacity, string bedType, decimal basePrice,
        int floor, int rooms)
    {
        var type = new RoomType
        {
            Name = name,
            Description = $"{name} room for up to {capacity} guest(s).",
            Capacity = capacity,
            BedType = bedType,
            Equipment = "TV, desk, private bathroom",
            BasePrice = basePrice,
            SeasonalPrices =
            [
                // Low season: 20 % cheaper. High season: 30 % more, and 40 % more at weekends.
                new SeasonalPrice
                {
                    StartDate = new DateTime(2027, 3, 1), EndDate = new DateTime(2027, 4, 30),
                    Price = basePrice * 0.8m
                },
                new SeasonalPrice
                {
                    StartDate = new DateTime(2027, 7, 1), EndDate = new DateTime(2027, 8, 31),
                    Price = basePrice * 1.3m, WeekendPrice = basePrice * 1.4m
                }
            ]
        };

        hotel.RoomTypes.Add(type);

        for (var number = 1; number <= rooms; number++)
        {
            hotel.Rooms.Add(new Room { RoomNumber = $"{floor}0{number}", Floor = floor, RoomType = type });
        }
    }

    /// <summary>One reservation per useful situation, dated around today so every screen has something to show.</summary>
    private void AddSampleReservations(Customer customer, Hotel hotel)
    {
        var today = clock.GetLocalNow().Date;

        AddReservation(1, customer, hotel, "101", today.AddDays(-10), 3, ReservationStatus.CheckedOut);
        AddReservation(2, customer, hotel, "201", today.AddDays(-2), 2, ReservationStatus.CheckedIn);
        AddReservation(3, customer, hotel, "202", today, 3, ReservationStatus.Confirmed);
        AddReservation(4, customer, hotel, "301", today.AddDays(14), 2, ReservationStatus.Confirmed);
        AddReservation(5, customer, hotel, "102", today.AddDays(20), 1, ReservationStatus.Cancelled);
        AddReservation(6, customer, hotel, "103", today.AddDays(25), 2, ReservationStatus.Pending);
    }

    private void AddReservation(int number, Customer customer, Hotel hotel, string roomNumber, DateTime checkIn,
        int nights, ReservationStatus status)
    {
        var room = hotel.Rooms.Single(r => r.RoomNumber == roomNumber);
        var rate = room.RoomType.BasePrice;
        var bookedOn = checkIn.AddDays(-30);

        var reservation = new Reservation
        {
            Reference = $"BK-DEMO-{number:0000}",
            Customer = customer,
            BookingDate = bookedOn,
            CheckInDate = checkIn,
            CheckOutDate = checkIn.AddDays(nights),
            Adults = 1,
            TotalAmount = nights * rate * (1 + TaxRate),
            Status = status,
            Rooms = [new ReservationRoom { Room = room, RatePerNight = rate }]
        };

        if (status is ReservationStatus.Confirmed or ReservationStatus.CheckedIn or ReservationStatus.CheckedOut)
        {
            reservation.Payments.Add(new Payment
            {
                Amount = reservation.TotalAmount,
                PaymentDate = bookedOn,
                Method = PaymentMethod.CreditCard,
                Status = PaymentStatus.Successful,
                TransactionReference = $"SIM-DEMO-{number:0000}"
            });
            reservation.Invoice = new Invoice
            {
                InvoiceNumber = $"INV-DEMO-{number:0000}",
                IssueDate = bookedOn,
                TotalAmount = reservation.TotalAmount
            };
        }

        if (status == ReservationStatus.CheckedIn)
        {
            room.Status = RoomStatus.Occupied;
        }

        db.Reservations.Add(reservation);
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Seeding failed: " + string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
