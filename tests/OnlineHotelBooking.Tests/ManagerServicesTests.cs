using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Application.Manager;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Tests;

/// <summary>Tests of the hotel manager services: hotel scope, business rules and report figures.</summary>
public class ManagerServicesTests
{
    private sealed class FakeUser(string? id) : ICurrentUser
    {
        public Task<string?> GetUserIdAsync() => Task.FromResult(id);
    }

    private sealed record Context(TestDatabase Db, string ManagerId, int HotelId, int OtherHotelId) : IDisposable
    {
        public ICurrentUser Manager => new FakeUser(ManagerId);
        public void Dispose() => Db.Dispose();
    }

    /// <summary>A seeded database, a manager with a hotel, and a hotel that is not theirs.</summary>
    private static async Task<Context> SetUpAsync()
    {
        var db = new TestDatabase();
        await db.SeedAsync();
        await using var context = db.CreateContext();

        var mine = await context.Hotels.FirstAsync(h => h.ManagerId != null);
        var managerId = mine.ManagerId!;
        var other = await context.Hotels.FirstOrDefaultAsync(h => h.ManagerId != managerId);
        if (other is null)
        {
            other = new Hotel { Name = "Other hotel", City = "Kribi", Country = "Cameroon", Address = "1 Sea road",
                PhoneNumber = "+237600000000", Email = "other@example.com", Stars = 3 };
            context.Hotels.Add(other);
            await context.SaveChangesAsync();
        }

        return new Context(db, managerId, mine.Id, other.Id);
    }

    [Fact]
    public async Task Manager_sees_only_the_hotels_assigned_to_them()
    {
        using var c = await SetUpAsync();
        var service = new ManagerHotelService(c.Db.Factory, c.Manager, TimeProvider.System);

        var hotels = await service.GetMyHotelsAsync();

        Assert.NotEmpty(hotels);
        Assert.Contains(hotels, h => h.Id == c.HotelId);
        Assert.DoesNotContain(hotels, h => h.Id == c.OtherHotelId);
    }

    [Fact]
    public async Task Manager_cannot_read_a_hotel_that_is_not_assigned_to_them()
    {
        using var c = await SetUpAsync();
        var service = new RoomManagementService(c.Db.Factory, c.Manager, TimeProvider.System);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetPageAsync(c.OtherHotelId, new RoomQuery()));
    }

    [Fact]
    public async Task Anonymous_user_cannot_use_manager_services()
    {
        using var c = await SetUpAsync();
        var service = new RoomTypeService(c.Db.Factory, new FakeUser(null), TimeProvider.System);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetPageAsync(c.HotelId, new RoomTypeQuery()));
    }

    [Fact]
    public async Task Room_number_must_be_unique_in_the_hotel()
    {
        using var c = await SetUpAsync();
        var service = new RoomManagementService(c.Db.Factory, c.Manager, TimeProvider.System);
        var existing = (await service.GetPageAsync(c.HotelId, new RoomQuery())).Items[0];

        var ex = await Assert.ThrowsAsync<ManagerRuleException>(() => service.SaveAsync(c.HotelId, null,
            new RoomInput { RoomNumber = existing.RoomNumber, Floor = 1, RoomTypeId = existing.RoomTypeId }));

        Assert.Equal("Room number already exists.", ex.Message);
    }

    [Fact]
    public async Task A_room_can_keep_its_own_number_when_it_is_edited()
    {
        using var c = await SetUpAsync();
        var service = new RoomManagementService(c.Db.Factory, c.Manager, TimeProvider.System);
        var existing = (await service.GetPageAsync(c.HotelId, new RoomQuery())).Items[0];

        await service.SaveAsync(c.HotelId, existing.Id,
            new RoomInput { RoomNumber = existing.RoomNumber, Floor = existing.Floor, RoomTypeId = existing.RoomTypeId, Status = RoomStatus.OutOfService });

        var updated = (await service.GetPageAsync(c.HotelId, new RoomQuery(Search: existing.RoomNumber))).Items
            .Single(r => r.Id == existing.Id);
        Assert.Equal(RoomStatus.OutOfService, updated.Status);
    }

    [Fact]
    public async Task New_room_is_added_and_appears_in_the_list()
    {
        using var c = await SetUpAsync();
        var service = new RoomManagementService(c.Db.Factory, c.Manager, TimeProvider.System);
        var typeId = (await service.GetPageAsync(c.HotelId, new RoomQuery())).Items[0].RoomTypeId;

        await service.SaveAsync(c.HotelId, null, new RoomInput { RoomNumber = "X900", Floor = 9, RoomTypeId = typeId });

        var found = await service.GetPageAsync(c.HotelId, new RoomQuery(Search: "x900"));
        Assert.Single(found.Items);
        Assert.Equal(9, found.Items[0].Floor);
    }

    [Fact]
    public async Task Room_type_with_rooms_cannot_be_deleted()
    {
        using var c = await SetUpAsync();
        var service = new RoomTypeService(c.Db.Factory, c.Manager, TimeProvider.System);
        var withRooms = (await service.GetPageAsync(c.HotelId, new RoomTypeQuery())).Items.First(t => t.RoomCount > 0);

        await Assert.ThrowsAsync<ManagerRuleException>(() => service.DeleteAsync(c.HotelId, withRooms.Id));
    }

    [Fact]
    public async Task Room_type_name_must_be_unique_in_the_hotel()
    {
        using var c = await SetUpAsync();
        var service = new RoomTypeService(c.Db.Factory, c.Manager, TimeProvider.System);
        var existing = (await service.GetPageAsync(c.HotelId, new RoomTypeQuery())).Items[0];

        await Assert.ThrowsAsync<ManagerRuleException>(() => service.SaveAsync(c.HotelId, null,
            new RoomTypeInput { Name = existing.Name.ToUpperInvariant(), BedType = "King", Capacity = 2, BasePrice = 10000 }));
    }

    [Fact]
    public async Task Seasonal_prices_of_the_same_room_type_cannot_overlap()
    {
        using var c = await SetUpAsync();
        var types = new RoomTypeService(c.Db.Factory, c.Manager, TimeProvider.System);
        var service = new SeasonalPriceService(c.Db.Factory, c.Manager, TimeProvider.System);
        var typeId = (await types.GetOptionsAsync(c.HotelId))[0].Id;

        await service.SaveAsync(c.HotelId, null, new SeasonalPriceInput
            { RoomTypeId = typeId, StartDate = new DateTime(2040, 6, 1), EndDate = new DateTime(2040, 6, 30), Price = 50000 });

        await Assert.ThrowsAsync<ManagerRuleException>(() => service.SaveAsync(c.HotelId, null, new SeasonalPriceInput
            { RoomTypeId = typeId, StartDate = new DateTime(2040, 6, 15), EndDate = new DateTime(2040, 7, 15), Price = 60000 }));
    }

    [Fact]
    public async Task Seasonal_price_starting_the_day_after_another_ends_is_accepted()
    {
        using var c = await SetUpAsync();
        var types = new RoomTypeService(c.Db.Factory, c.Manager, TimeProvider.System);
        var service = new SeasonalPriceService(c.Db.Factory, c.Manager, TimeProvider.System);
        var typeId = (await types.GetOptionsAsync(c.HotelId))[0].Id;

        await service.SaveAsync(c.HotelId, null, new SeasonalPriceInput
            { RoomTypeId = typeId, StartDate = new DateTime(2041, 1, 1), EndDate = new DateTime(2041, 1, 31), Price = 50000 });
        await service.SaveAsync(c.HotelId, null, new SeasonalPriceInput
            { RoomTypeId = typeId, StartDate = new DateTime(2041, 2, 1), EndDate = new DateTime(2041, 2, 28), Price = 70000 });

        var rows = await service.GetAllAsync(c.HotelId, typeId);
        Assert.Contains(rows, r => r.StartDate == new DateTime(2041, 2, 1));
    }

    [Fact]
    public async Task Price_preview_uses_the_weekend_price_on_friday_and_saturday_nights()
    {
        using var c = await SetUpAsync();
        var types = new RoomTypeService(c.Db.Factory, c.Manager, TimeProvider.System);
        var service = new SeasonalPriceService(c.Db.Factory, c.Manager, TimeProvider.System);
        var typeId = (await types.GetOptionsAsync(c.HotelId))[0].Id;
        // 2042-03-03 is a Monday; the period covers Monday to Sunday.
        await service.SaveAsync(c.HotelId, null, new SeasonalPriceInput
            { RoomTypeId = typeId, StartDate = new DateTime(2042, 3, 3), EndDate = new DateTime(2042, 3, 9), Price = 40000, WeekendPrice = 55000 });

        var preview = await service.PreviewAsync(c.HotelId, typeId, new DateTime(2042, 3, 3), new DateTime(2042, 3, 10));

        Assert.Equal(7, preview.Nights);
        Assert.Equal(5 * 40000m + 2 * 55000m, preview.Total);
    }

    [Fact]
    public async Task Service_already_used_by_guests_cannot_be_deleted()
    {
        using var c = await SetUpAsync();
        var service = new ExtraServiceService(c.Db.Factory, c.Manager, TimeProvider.System);
        await service.SaveAsync(c.HotelId, null, new ExtraServiceInput { Name = "Test laundry", UnitPrice = 2500 });
        var created = (await service.GetPageAsync(c.HotelId, new ExtraServiceQuery("Test laundry"))).Items.Single();

        await using (var db = c.Db.CreateContext())
        {
            var reservationId = await db.Reservations.Select(r => r.Id).FirstAsync();
            db.ServiceConsumptions.Add(new ServiceConsumption
            {
                ReservationId = reservationId, HotelServiceId = created.Id, Quantity = 1,
                TotalPrice = 2500, ConsumptionDate = DateTime.Today
            });
            await db.SaveChangesAsync();
        }

        await Assert.ThrowsAsync<ManagerRuleException>(() => service.DeleteAsync(c.HotelId, created.Id));
        await service.SetActiveAsync(c.HotelId, created.Id, false);
        var after = (await service.GetPageAsync(c.HotelId, new ExtraServiceQuery("Test laundry"))).Items.Single();
        Assert.False(after.IsActive);
    }

    [Fact]
    public async Task Report_counts_only_active_reservations_as_sold_nights()
    {
        using var c = await SetUpAsync();
        int soldRoomId, cancelledRoomId;
        string customerId;
        await using (var db = c.Db.CreateContext())
        {
            customerId = await db.Users.OfType<Customer>().Select(u => u.Id).FirstAsync();
            var rooms = await db.Rooms.Where(r => r.HotelId == c.HotelId).OrderBy(r => r.Id).Take(2).ToListAsync();
            soldRoomId = rooms[0].Id;
            cancelledRoomId = rooms[1].Id;
        }

        await using (var db = c.Db.CreateContext())
        {
            // 2 nights sold at 10 000 and one cancelled reservation, in a period without other data.
            db.Reservations.Add(NewReservation("T-SOLD", customerId, ReservationStatus.Confirmed, soldRoomId, 10000));
            db.Reservations.Add(NewReservation("T-CANC", customerId, ReservationStatus.Cancelled, cancelledRoomId, 10000));
            await db.SaveChangesAsync();
        }

        var report = await new ManagerReportService(c.Db.Factory, c.Manager)
            .GetReportAsync(c.HotelId, new ReportRequest(new DateTime(2045, 5, 1), new DateTime(2045, 5, 10)));

        int roomCount;
        await using (var db = c.Db.CreateContext())
        {
            roomCount = await db.Rooms.CountAsync(r => r.HotelId == c.HotelId);
        }

        Assert.Equal(2, report.Kpis.NightsSold);
        Assert.Equal(20000m, report.Kpis.Revenue);
        Assert.Equal(10000m, report.Kpis.AverageDailyRate);
        Assert.Equal(1, report.Kpis.Cancellations);
        Assert.Equal(1, report.Kpis.Bookings);
        Assert.Equal(2 * 100.0 / (roomCount * 10), report.Kpis.OccupancyRate, 6);
    }

    [Fact]
    public async Task Report_refuses_an_end_date_before_the_start_date()
    {
        using var c = await SetUpAsync();
        var service = new ManagerReportService(c.Db.Factory, c.Manager);

        await Assert.ThrowsAsync<ManagerRuleException>(() => service.GetReportAsync(c.HotelId,
            new ReportRequest(new DateTime(2045, 5, 10), new DateTime(2045, 5, 1))));
    }

    private static Reservation NewReservation(string reference, string customerId, ReservationStatus status, int roomId, decimal rate) =>
        new()
        {
            Reference = reference,
            CustomerId = customerId,
            BookingDate = new DateTime(2045, 1, 1),
            CheckInDate = new DateTime(2045, 5, 3),
            CheckOutDate = new DateTime(2045, 5, 5),
            Adults = 1,
            TotalAmount = rate * 2,
            Status = status,
            Rooms = [new ReservationRoom { RoomId = roomId, RatePerNight = rate }]
        };
}
