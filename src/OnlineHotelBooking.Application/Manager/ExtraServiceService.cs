using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Manager;

public sealed class ExtraServiceService(
    IDbContextFactory<ApplicationDbContext> factory, ICurrentUser currentUser, TimeProvider clock)
    : IExtraServiceService
{
    public async Task<PagedResult<ExtraServiceRow>> GetPageAsync(int hotelId, ExtraServiceQuery query)
    {
        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var services = db.HotelServices.AsNoTracking().Where(s => s.HotelId == hotelId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            services = services.Where(s => s.Name.ToLower().Contains(search) || s.Description.ToLower().Contains(search));
        }

        if (query.Active is { } active)
        {
            services = services.Where(s => s.IsActive == active);
        }

        var total = await services.CountAsync();
        var (page, size) = ManagerScope.ClampPage(query.Page, query.PageSize, total);

        var items = await services
            .OrderBy(s => s.Name)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(s => new ExtraServiceRow(s.Id, s.Name, s.Description, s.UnitPrice, s.IsActive,
                db.ServiceConsumptions.Count(c => c.HotelServiceId == s.Id)))
            .ToListAsync();

        return new PagedResult<ExtraServiceRow>(items, total, page, size);
    }

    public async Task SaveAsync(int hotelId, int? serviceId, ExtraServiceInput input)
    {
        await using var db = await factory.CreateDbContextAsync();
        var userId = await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var name = input.Name.Trim();
        var duplicate = await db.HotelServices.AnyAsync(s =>
            s.HotelId == hotelId && s.Id != serviceId && s.Name.ToLower() == name.ToLower());
        if (duplicate)
        {
            throw new ManagerRuleException($"A service named \"{name}\" already exists in this hotel.");
        }

        HotelService service;
        if (serviceId is { } id)
        {
            service = await db.HotelServices.SingleOrDefaultAsync(s => s.Id == id && s.HotelId == hotelId)
                ?? throw new ManagerRuleException("This service no longer exists.");
        }
        else
        {
            service = new HotelService { HotelId = hotelId };
            db.HotelServices.Add(service);
        }

        service.Name = name;
        service.Description = input.Description.Trim();
        service.UnitPrice = input.UnitPrice;
        service.IsActive = input.IsActive;

        await db.SaveChangesAsync();

        ManagerScope.Audit(db, clock, userId, serviceId is null ? "Create extra service" : "Update extra service",
            nameof(HotelService), service.Id);
        await db.SaveChangesAsync();
    }

    public async Task SetActiveAsync(int hotelId, int serviceId, bool isActive)
    {
        await using var db = await factory.CreateDbContextAsync();
        var userId = await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var service = await db.HotelServices.SingleOrDefaultAsync(s => s.Id == serviceId && s.HotelId == hotelId)
            ?? throw new ManagerRuleException("This service no longer exists.");

        service.IsActive = isActive;
        ManagerScope.Audit(db, clock, userId, isActive ? "Activate extra service" : "Deactivate extra service",
            nameof(HotelService), serviceId);
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int hotelId, int serviceId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var userId = await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var service = await db.HotelServices.SingleOrDefaultAsync(s => s.Id == serviceId && s.HotelId == hotelId)
            ?? throw new ManagerRuleException("This service no longer exists.");

        var used = await db.ServiceConsumptions.AnyAsync(c => c.HotelServiceId == serviceId);
        if (used)
        {
            throw new ManagerRuleException(
                $"\"{service.Name}\" was already used by guests, so it cannot be deleted. Deactivate it instead.");
        }

        db.HotelServices.Remove(service);
        ManagerScope.Audit(db, clock, userId, "Delete extra service", nameof(HotelService), serviceId);
        await db.SaveChangesAsync();
    }
}
