using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Manager;

public sealed class RoomManagementService(
    IDbContextFactory<ApplicationDbContext> factory, ICurrentUser currentUser, TimeProvider clock)
    : IRoomManagementService
{
    public async Task<PagedResult<RoomRow>> GetPageAsync(int hotelId, RoomQuery query)
    {
        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var rooms = db.Rooms.AsNoTracking().Where(r => r.HotelId == hotelId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            rooms = rooms.Where(r => r.RoomNumber.ToLower().Contains(search));
        }

        if (query.Floor is { } floor)
        {
            rooms = rooms.Where(r => r.Floor == floor);
        }

        if (query.RoomTypeId is { } typeId)
        {
            rooms = rooms.Where(r => r.RoomTypeId == typeId);
        }

        if (query.Status is { } status)
        {
            rooms = rooms.Where(r => r.Status == status);
        }

        var total = await rooms.CountAsync();

        IOrderedQueryable<Room> ordered = (query.Sort, query.Descending) switch
        {
            (RoomSort.Floor, false) => rooms.OrderBy(r => r.Floor).ThenBy(r => r.RoomNumber),
            (RoomSort.Floor, true) => rooms.OrderByDescending(r => r.Floor).ThenBy(r => r.RoomNumber),
            (RoomSort.Type, false) => rooms.OrderBy(r => r.RoomType.Name).ThenBy(r => r.RoomNumber),
            (RoomSort.Type, true) => rooms.OrderByDescending(r => r.RoomType.Name).ThenBy(r => r.RoomNumber),
            (RoomSort.Status, false) => rooms.OrderBy(r => r.Status).ThenBy(r => r.RoomNumber),
            (RoomSort.Status, true) => rooms.OrderByDescending(r => r.Status).ThenBy(r => r.RoomNumber),
            (_, true) => rooms.OrderByDescending(r => r.RoomNumber),
            _ => rooms.OrderBy(r => r.RoomNumber)
        };

        var (page, size) = ManagerScope.ClampPage(query.Page, query.PageSize, total);
        var items = await ordered
            .Skip((page - 1) * size)
            .Take(size)
            .Select(r => new RoomRow(r.Id, r.RoomNumber, r.Floor, r.RoomTypeId, r.RoomType.Name, r.Status))
            .ToListAsync();

        return new PagedResult<RoomRow>(items, total, page, size);
    }

    public async Task<int> SaveAsync(int hotelId, int? roomId, RoomInput input)
    {
        await using var db = await factory.CreateDbContextAsync();
        var userId = await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var number = input.RoomNumber.Trim();
        var duplicate = await db.Rooms.AnyAsync(r =>
            r.HotelId == hotelId && r.Id != roomId && r.RoomNumber.ToLower() == number.ToLower());
        if (duplicate)
        {
            throw new ManagerRuleException("Room number already exists.");
        }

        // The room type must belong to the same hotel.
        var typeBelongsToHotel = await db.RoomTypes.AnyAsync(t => t.Id == input.RoomTypeId && t.HotelId == hotelId);
        if (!typeBelongsToHotel)
        {
            throw new ManagerRuleException("Choose a room type of this hotel.");
        }

        Room room;
        if (roomId is { } id)
        {
            room = await db.Rooms.SingleOrDefaultAsync(r => r.Id == id && r.HotelId == hotelId)
                ?? throw new ManagerRuleException("This room no longer exists.");
        }
        else
        {
            room = new Room { HotelId = hotelId };
            db.Rooms.Add(room);
        }

        room.RoomNumber = number;
        room.Floor = input.Floor;
        room.RoomTypeId = input.RoomTypeId;
        room.Status = input.Status;

        await db.SaveChangesAsync();

        ManagerScope.Audit(db, clock, userId, roomId is null ? "Create room" : "Update room", nameof(Room), room.Id);
        await db.SaveChangesAsync();
        return room.Id;
    }

    public async Task DeleteAsync(int hotelId, int roomId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var userId = await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var room = await db.Rooms.SingleOrDefaultAsync(r => r.Id == roomId && r.HotelId == hotelId)
            ?? throw new ManagerRuleException("This room no longer exists.");

        var hasReservations = await db.ReservationRooms.AnyAsync(l => l.RoomId == roomId);
        if (hasReservations)
        {
            throw new ManagerRuleException(
                $"Room {room.RoomNumber} appears in reservations, so it cannot be deleted. Set its status to \"Out of service\" instead.");
        }

        db.Rooms.Remove(room);
        ManagerScope.Audit(db, clock, userId, "Delete room", nameof(Room), roomId);
        await db.SaveChangesAsync();
    }
}
