using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Application.Services;
using OnlineHotelBooking.Domain;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Tests;

public class StaffServiceTests
{
    [Fact]
    public async Task GetStaff_NeverReturnsCustomers()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = CreateService(database);

        var result = await service.GetStaffAsync(new StaffListQuery());

        Assert.Equal(3, result.TotalCount);
        Assert.DoesNotContain(result.Items, p => p.Email == "customer@stayease.test");
    }

    [Fact]
    public async Task GetStaff_FilteredByHotel_ReturnsItsManagerAndReceptionist()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = CreateService(database);
        var hotelId = await GetHotelIdAsync(database, "StayEase Douala");

        var result = await service.GetStaffAsync(new StaffListQuery { HotelId = hotelId });

        Assert.Equal([Roles.HotelManager, Roles.Receptionist], result.Items.Select(p => p.Role).Order());
    }

    [Fact]
    public async Task CreateStaff_Receptionist_SavesTheRoleAndTheHotel()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = CreateService(database);
        var hotelId = await GetHotelIdAsync(database, "StayEase Kribi");

        var error = await service.CreateStaffAsync(NewStaff(Roles.Receptionist, hotelId));

        Assert.Null(error);
        await using var db = database.CreateContext();
        var receptionist = await db.Receptionists.SingleAsync(r => r.Email == "new@stayease.test");
        Assert.Equal(hotelId, receptionist.HotelId);
        Assert.True(await db.UserRoles.AnyAsync(r => r.UserId == receptionist.Id));
    }

    [Fact]
    public async Task CreateStaff_ReceptionistWithoutHotel_IsRejected()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = CreateService(database);

        var error = await service.CreateStaffAsync(NewStaff(Roles.Receptionist, hotelId: null));

        Assert.NotNull(error);
    }

    [Fact]
    public async Task CreateStaff_Manager_BecomesTheManagerOfTheHotel()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = CreateService(database);
        var hotelId = await GetHotelIdAsync(database, "StayEase Kribi");

        var error = await service.CreateStaffAsync(NewStaff(Roles.HotelManager, hotelId));

        Assert.Null(error);
        await using var db = database.CreateContext();
        var hotel = await db.Hotels.Include(h => h.Manager).SingleAsync(h => h.Id == hotelId);
        Assert.Equal("new@stayease.test", hotel.Manager!.Email);
    }

    [Fact]
    public async Task CreateStaff_ManagerForAHotelThatHasOne_IsRejected()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = CreateService(database);
        var hotelId = await GetHotelIdAsync(database, "StayEase Douala");

        var error = await service.CreateStaffAsync(NewStaff(Roles.HotelManager, hotelId));

        Assert.NotNull(error);
    }

    [Fact]
    public async Task CreateStaff_WithUsedEmail_IsRejected()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = CreateService(database);
        var input = NewStaff(Roles.Administrator, hotelId: null);
        input.Email = "manager@stayease.test";

        var error = await service.CreateStaffAsync(input);

        Assert.Equal("This email is already used.", error);
    }

    [Fact]
    public async Task SetActive_False_DisablesTheAccount()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = CreateService(database);
        var id = await GetUserIdAsync(database, "reception@stayease.test");

        var error = await service.SetActiveAsync(id, false, currentUserId: "another-user");

        Assert.Null(error);
        await using var db = database.CreateContext();
        Assert.Equal(UserStatus.Disabled, (await db.Users.SingleAsync(u => u.Id == id)).Status);
    }

    [Fact]
    public async Task SetActive_OnYourOwnAccount_IsRejected()
    {
        using var database = new TestDatabase();
        await database.SeedAsync();
        var service = CreateService(database);
        var id = await GetUserIdAsync(database, "admin@stayease.test");

        var error = await service.SetActiveAsync(id, false, currentUserId: id);

        Assert.NotNull(error);
    }

    [Fact]
    public void GeneratedPassword_RespectsThePasswordRules()
    {
        var password = PasswordGenerator.Create();

        Assert.True(password.Length >= 8);
        Assert.Contains(password, char.IsUpper);
        Assert.Contains(password, char.IsLower);
        Assert.Contains(password, char.IsDigit);
        Assert.Contains(password, c => !char.IsLetterOrDigit(c));
    }

    private static StaffService CreateService(TestDatabase database) =>
        new(database.Factory, database.ScopeFactory, TimeProvider.System, database.Audit);

    private static StaffInput NewStaff(string role, int? hotelId) => new()
    {
        FirstName = "Mireille",
        LastName = "Ndongo",
        Email = "new@stayease.test",
        PhoneNumber = "+237 677 451 280",
        Role = role,
        HotelId = hotelId,
        Password = "StayEase#2026"
    };

    private static async Task<int> GetHotelIdAsync(TestDatabase database, string name)
    {
        await using var db = database.CreateContext();
        return (await db.Hotels.SingleAsync(h => h.Name == name)).Id;
    }

    private static async Task<string> GetUserIdAsync(TestDatabase database, string email)
    {
        await using var db = database.CreateContext();
        return (await db.Users.SingleAsync(u => u.Email == email)).Id;
    }
}