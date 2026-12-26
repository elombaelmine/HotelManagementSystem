using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Manager;

public sealed class RoomTypeService(
    IDbContextFactory<ApplicationDbContext> factory, ICurrentUser currentUser, TimeProvider clock)
    : IRoomTypeService
{
    public async Task<PagedResult<RoomTypeRow>> GetPageAsync(int hotelId, RoomTypeQuery query)
    {
        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var types = db.RoomTypes.AsNoTracking().Where(t => t.HotelId == hotelId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            types = types.Where(t => t.Name.ToLower().Contains(search) || t.BedType.ToLower().Contains(search));
        }

        if (query.MinCapacity is { } minCapacity)
        {
            types = types.Where(t => t.Capacity >= minCapacity);
        }

        var total = await types.CountAsync();

        IOrderedQueryable<RoomType> ordered = (query.Sort, query.Descending) switch
        {
            (RoomTypeSort.Capacity, false) => types.OrderBy(t => t.Capacity).ThenBy(t => t.Name),
            (RoomTypeSort.Capacity, true) => types.OrderByDescending(t => t.Capacity).ThenBy(t => t.Name),
            (RoomTypeSort.Price, false) => types.OrderBy(t => t.BasePrice).ThenBy(t => t.Name),
            (RoomTypeSort.Price, true) => types.OrderByDescending(t => t.BasePrice).ThenBy(t => t.Name),
            (RoomTypeSort.Rooms, false) => types.OrderBy(t => t.Rooms.Count).ThenBy(t => t.Name),
            (RoomTypeSort.Rooms, true) => types.OrderByDescending(t => t.Rooms.Count).ThenBy(t => t.Name),
            (_, true) => types.OrderByDescending(t => t.Name),
            _ => types.OrderBy(t => t.Name)
        };

        var (page, size) = ManagerScope.ClampPage(query.Page, query.PageSize, total);
        var rows = await ordered
            .Skip((page - 1) * size)
            .Take(size)
            .Select(t => new
            {
                t.Id, t.Name, t.Description, t.Capacity, t.BedType, t.Equipment, t.BasePrice,
                RoomCount = t.Rooms.Count
            })
            .ToListAsync();

        var items = rows
            .Select(r => new RoomTypeRow(r.Id, r.Name, r.Description, r.Capacity, r.BedType,
                SplitEquipment(r.Equipment), r.BasePrice, r.RoomCount))
            .ToList();

        return new PagedResult<RoomTypeRow>(items, total, page, size);
    }

    public async Task<int> SaveAsync(int hotelId, int? roomTypeId, RoomTypeInput input)
    {
        await using var db = await factory.CreateDbContextAsync();
        var userId = await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var name = input.Name.Trim();
        var duplicate = await db.RoomTypes.AnyAsync(t =>
            t.HotelId == hotelId && t.Id != roomTypeId && t.Name.ToLower() == name.ToLower());
        if (duplicate)
        {
            throw new ManagerRuleException($"A room type named \"{name}\" already exists in this hotel.");
        }

        RoomType type;
        if (roomTypeId is { } id)
        {
            type = await db.RoomTypes.SingleOrDefaultAsync(t => t.Id == id && t.HotelId == hotelId)
                ?? throw new ManagerRuleException("This room type no longer exists.");
        }
        else
        {
            type = new RoomType { HotelId = hotelId };
            db.RoomTypes.Add(type);
        }

        type.Name = name;
        type.Description = input.Description.Trim();
        type.Capacity = input.Capacity;
        type.BedType = input.BedType.Trim();
        type.Equipment = string.Join(", ", SplitEquipment(input.Equipment));
        type.BasePrice = input.BasePrice;

        await db.SaveChangesAsync();

        ManagerScope.Audit(db, clock, userId, roomTypeId is null ? "Create room type" : "Update room type",
            nameof(RoomType), type.Id);
        await db.SaveChangesAsync();
        return type.Id;
    }

    public async Task DeleteAsync(int hotelId, int roomTypeId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var userId = await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var type = await db.RoomTypes.SingleOrDefaultAsync(t => t.Id == roomTypeId && t.HotelId == hotelId)
            ?? throw new ManagerRuleException("This room type no longer exists.");

        var roomCount = await db.Rooms.CountAsync(r => r.RoomTypeId == roomTypeId);
        if (roomCount > 0)
        {
            throw new ManagerRuleException(
                $"\"{type.Name}\" still has {roomCount} room(s). Delete or move those rooms first.");
        }

        // Its seasonal prices are deleted with it.
        db.RoomTypes.Remove(type);
        ManagerScope.Audit(db, clock, userId, "Delete room type", nameof(RoomType), roomTypeId);
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<RoomTypeOption>> GetOptionsAsync(int hotelId)
    {
        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        return await db.RoomTypes.AsNoTracking()
            .Where(t => t.HotelId == hotelId)
            .OrderBy(t => t.Name)
            .Select(t => new RoomTypeOption(t.Id, t.Name))
            .ToListAsync();
    }

    private static List<string> SplitEquipment(string equipment) =>
        equipment.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
}
