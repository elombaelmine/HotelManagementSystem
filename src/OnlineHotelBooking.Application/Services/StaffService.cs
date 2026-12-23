using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Domain.Enums;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Services;

public class StaffService(
    IDbContextFactory<ApplicationDbContext> factory,
    IServiceScopeFactory scopeFactory,
    TimeProvider clock,
    IAuditService audit) : IStaffService
{
    public async Task<PagedResult<StaffListItem>> GetStaffAsync(StaffListQuery query)
    {
        await using var db = await factory.CreateDbContextAsync();

        // Customers are not staff.
        var staff = db.Users.Where(u => !(u is Customer));

        // 1. Filter
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            staff = staff.Where(u =>
                (u.FirstName + " " + u.LastName).Contains(search) || u.Email!.Contains(search));
        }

        staff = query.Role switch
        {
            Roles.Administrator => staff.Where(u => u is Administrator),
            Roles.HotelManager => staff.Where(u => u is HotelManager),
            Roles.Receptionist => staff.Where(u => u is Receptionist),
            _ => staff
        };

        if (query.HotelId is int hotelId)
        {
            staff = staff.Where(u =>
                (u is Receptionist && ((Receptionist)u).HotelId == hotelId) ||
                (u is HotelManager && ((HotelManager)u).Hotels.Any(h => h.Id == hotelId)));
        }

        // 2. Count, 3. sort, 4. take one page
        var totalCount = await staff.CountAsync();

        var users = await staff
            .Include(u => ((Receptionist)u).Hotel)
            .Include(u => ((HotelManager)u).Hotels)
            .OrderBy(u => u.FirstName).ThenBy(u => u.LastName).ThenBy(u => u.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .AsNoTracking()
            .ToListAsync();

        return new PagedResult<StaffListItem>(users.Select(ToListItem).ToList(), totalCount, query.Page, query.PageSize);
    }

    public async Task<IReadOnlyList<HotelOption>> GetHotelsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();

        return await db.Hotels
            .OrderBy(h => h.Name)
            .Select(h => new HotelOption(h.Id, h.Name))
            .ToListAsync();
    }

    public async Task<string?> CreateStaffAsync(StaffInput input)
    {
        // UserManager and this DbContext come from the same scope, so they share one transaction.
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // An administrator works for the whole group.
        var hotel = input.Role == Roles.Administrator
            ? null
            : await db.Hotels.FirstOrDefaultAsync(h => h.Id == input.HotelId);

        if (input.Role == Roles.Receptionist && hotel is null)
        {
            return "Choose the hotel of this receptionist.";
        }

        if (input.Role == Roles.HotelManager && hotel?.ManagerId is not null)
        {
            return $"{hotel.Name} already has a manager. Change it on the Hotels page.";
        }

        // Accounts are never deleted, so counting them always gives a new number.
        var employeeId = $"EMP-{await db.Users.CountAsync(u => !(u is Customer)) + 1:000}";

        ApplicationUser user;
        switch (input.Role)
        {
            case Roles.Administrator:
                user = new Administrator();
                break;
            case Roles.HotelManager:
                user = new HotelManager { EmployeeId = employeeId };
                break;
            case Roles.Receptionist:
                user = new Receptionist { EmployeeId = employeeId, HotelId = hotel!.Id };
                break;
            default:
                return "Choose a role.";
        }

        user.FirstName = input.FirstName.Trim();
        user.LastName = input.LastName.Trim();
        user.UserName = input.Email.Trim();
        user.Email = input.Email.Trim();
        user.PhoneNumber = input.PhoneNumber.Trim();
        user.Status = input.IsActive ? UserStatus.Active : UserStatus.Disabled;
        user.CreatedAt = clock.GetUtcNow().UtcDateTime;

        // Everything or nothing: never an account without its role or its hotel.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var created = await userManager.CreateAsync(user, input.Password);
        if (!created.Succeeded)
        {
            return created.Errors.Any(e => e.Code.StartsWith("Duplicate"))
                ? "This email is already used."
                : string.Join(" ", created.Errors.Select(e => e.Description));
        }

        var roleAdded = await userManager.AddToRoleAsync(user, input.Role);
        if (!roleAdded.Succeeded)
        {
            return string.Join(" ", roleAdded.Errors.Select(e => e.Description));
        }

        if (user is HotelManager && hotel is not null)
        {
            hotel.ManagerId = user.Id;
            await db.SaveChangesAsync();
        }

        await transaction.CommitAsync();
        await audit.LogAsync(AuditTypes.Account, $"Created {input.Role} account {user.Email}", user.Id);
        return null;
    }

    public async Task<string?> SetActiveAsync(string id, bool isActive, string currentUserId)
    {
        if (id == currentUserId)
        {
            return "You cannot disable your own account.";
        }

        await using var db = await factory.CreateDbContextAsync();

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id && !(u is Customer));
        if (user is null)
        {
            return "This account no longer exists.";
        }

        user.Status = isActive ? UserStatus.Active : UserStatus.Disabled;
        await db.SaveChangesAsync();
        await audit.LogAsync(AuditTypes.Account, $"{(isActive ? "Activated" : "Disabled")} account {user.Email}", user.Id);
        return null;
    }

    private static StaffListItem ToListItem(ApplicationUser user)
    {
        var (role, hotelNames) = user switch
        {
            Administrator => (Roles.Administrator, "All hotels"),
            HotelManager manager => (Roles.HotelManager, string.Join(", ", manager.Hotels.Select(h => h.Name).Order())),
            Receptionist receptionist => (Roles.Receptionist, receptionist.Hotel.Name),
            _ => ("", "")
        };

        return new StaffListItem(user.Id, user.FullName, user.Email ?? "", role,
            hotelNames == "" ? "Not assigned" : hotelNames, user.Status);
    }
}