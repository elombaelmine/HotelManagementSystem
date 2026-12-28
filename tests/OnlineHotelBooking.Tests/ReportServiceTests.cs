using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Application.Services;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Tests;

/// <summary>The sample data is around today, so these tests use the year 2030, which is empty at first.</summary>
public class ReportServiceTests
{
    private static readonly ReportQuery June = new() { From = new DateTime(2030, 6, 1), To = new DateTime(2030, 6, 30) };

    [Fact]
    public async Task Occupancy_IsBookedNightsDividedByAvailableNights()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var hotel = await AddStayAsync(database, new DateTime(2030, 6, 10), nights: 6, ReservationStatus.Confirmed);

        var report = await GetHotelReportAsync(database, June, hotel.Id);

        Assert.Equal(6m / (hotel.Rooms.Count * 30), report.Occupancy);
        Assert.Equal(20_000m, report.AverageRate);
    }

    [Fact]
    public async Task Occupancy_OnlyCountsTheNightsInsideThePeriod()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        // Four nights: 29 and 30 June, then 1 and 2 July.
        var hotel = await AddStayAsync(database, new DateTime(2030, 6, 29), nights: 4, ReservationStatus.CheckedOut);

        var report = await GetHotelReportAsync(database, June, hotel.Id);

        Assert.Equal(2, report.Months.Single().BookedNights);
    }

    [Fact]
    public async Task CancelledReservation_IsCountedButDoesNotOccupyARoom()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var hotel = await AddStayAsync(database, new DateTime(2030, 6, 10), nights: 3, ReservationStatus.Cancelled);

        var report = await GetHotelReportAsync(database, June, hotel.Id);

        Assert.Equal(1, report.Bookings);
        Assert.Equal(1, report.Cancellations);
        Assert.Equal(0m, report.Occupancy);
    }

    [Fact]
    public async Task Revenue_IsTheSumOfSuccessfulPayments()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var hotel = await AddStayAsync(database, new DateTime(2030, 6, 10), nights: 2, ReservationStatus.Confirmed,
            new Payment { Amount = 30_000m, PaymentDate = new DateTime(2030, 6, 5), Status = PaymentStatus.Successful },
            new Payment { Amount = 10_000m, PaymentDate = new DateTime(2030, 6, 5), Status = PaymentStatus.Failed },
            new Payment { Amount = 5_000m, PaymentDate = new DateTime(2030, 7, 5), Status = PaymentStatus.Successful });

        var report = await GetHotelReportAsync(database, June, hotel.Id);

        Assert.Equal(30_000m, report.Revenue);
    }

    [Fact]
    public async Task CityFilter_ReturnsOnlyTheHotelsOfThatCity()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();

        var report = await new ReportService(database.Factory, TimeProvider.System)
            .GetReportAsync(new ReportQuery { From = June.From, To = June.To, City = "Kribi" });

        Assert.Equal("StayEase Kribi", Assert.Single(report.Hotels).Name);
    }

    [Fact]
    public void Query_WithTheDatesInTheWrongOrder_HasAnError()
    {
        Assert.NotNull(new ReportQuery { From = June.To, To = June.From }.GetError());
        Assert.Null(June.GetError());
    }

    private static async Task<HotelReport> GetHotelReportAsync(TestDatabase database, ReportQuery query, int hotelId)
    {
        var report = await new ReportService(database.Factory, TimeProvider.System).GetReportAsync(query);
        return report.Hotels.Single(h => h.Id == hotelId);
    }

    /// <summary>Adds one reservation in the first hotel, booked on 1 June 2030 at noon, for 20 000 FCFA per night.</summary>
    private static async Task<Hotel> AddStayAsync(TestDatabase database, DateTime checkIn, int nights,
        ReservationStatus status, params Payment[] payments)
    {
        await using var db = database.CreateContext();
        var hotel = await db.Hotels.Include(h => h.Rooms).FirstAsync(h => h.Name == "StayEase Douala");
        var customer = await db.Customers.FirstAsync();

        db.Reservations.Add(new Reservation
        {
            Reference = "BK-TEST",
            CustomerId = customer.Id,
            BookingDate = new DateTime(2030, 6, 1, 12, 0, 0),
            CheckInDate = checkIn,
            CheckOutDate = checkIn.AddDays(nights),
            Adults = 1,
            TotalAmount = nights * 20_000m,
            Status = status,
            Rooms = [new ReservationRoom { RoomId = hotel.Rooms.First().Id, RatePerNight = 20_000m }],
            Payments = payments.ToList()
        });
        await db.SaveChangesAsync();
        return hotel;
    }
}