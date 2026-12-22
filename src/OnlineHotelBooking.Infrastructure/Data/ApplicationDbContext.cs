using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Domain.Entities;

namespace OnlineHotelBooking.Infrastructure.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Administrator> Administrators => Set<Administrator>();
    public DbSet<HotelManager> HotelManagers => Set<HotelManager>();
    public DbSet<Receptionist> Receptionists => Set<Receptionist>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<PlatformSetting> PlatformSettings => Set<PlatformSetting>();

    public DbSet<Hotel> Hotels => Set<Hotel>();
    public DbSet<Amenity> Amenities => Set<Amenity>();
    public DbSet<HotelAmenity> HotelAmenities => Set<HotelAmenity>();
    public DbSet<HotelService> HotelServices => Set<HotelService>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<SeasonalPrice> SeasonalPrices => Set<SeasonalPrice>();
    public DbSet<Room> Rooms => Set<Room>();

    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ReservationRoom> ReservationRooms => Set<ReservationRoom>();
    public DbSet<ServiceConsumption> ServiceConsumptions => Set<ServiceConsumption>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureUsers(builder);
        ConfigureCatalogue(builder);
        ConfigureBooking(builder);
    }

    private static void ConfigureUsers(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(user =>
        {
            user.Ignore(u => u.FullName);
            user.Property(u => u.Status).HasConversion<string>().HasMaxLength(20);
            user.HasIndex(u => u.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();
        });

        // Both staff types share one column in AspNetUsers.
        builder.Entity<HotelManager>().Property(m => m.EmployeeId).HasColumnName("EmployeeId");
        builder.Entity<Receptionist>(receptionist =>
        {
            receptionist.Property(r => r.EmployeeId).HasColumnName("EmployeeId");
            receptionist.HasOne(r => r.Hotel).WithMany(h => h.Receptionists)
                .HasForeignKey(r => r.HotelId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AuditLog>(log =>
        {
            log.HasOne(l => l.User).WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Restrict);
            log.HasIndex(l => l.Timestamp);
        });

        builder.Entity<PlatformSetting>(setting =>
        {
            setting.Property(s => s.TaxRate).HasPrecision(5, 4);
            setting.Property(s => s.CancelFeeRate).HasPrecision(5, 4);
        });
    }

    private static void ConfigureCatalogue(ModelBuilder builder)
    {
        builder.Entity<Hotel>(hotel =>
        {
            hotel.Property(h => h.Status).HasConversion<string>().HasMaxLength(20);
            hotel.HasIndex(h => h.City);
            hotel.HasOne(h => h.Manager).WithMany(m => m.Hotels)
                .HasForeignKey(h => h.ManagerId).OnDelete(DeleteBehavior.Restrict);
            hotel.ToTable(t => t.HasCheckConstraint("CK_Hotels_Stars", "[Stars] BETWEEN 1 AND 5"));
        });

        builder.Entity<Amenity>().HasIndex(a => a.Name).IsUnique();
        builder.Entity<HotelAmenity>().HasKey(ha => new { ha.HotelId, ha.AmenityId });

        builder.Entity<HotelService>(service =>
        {
            service.HasOne(s => s.Hotel).WithMany(h => h.Services)
                .HasForeignKey(s => s.HotelId).OnDelete(DeleteBehavior.Restrict);
            service.ToTable(t => t.HasCheckConstraint("CK_HotelServices_UnitPrice", "[UnitPrice] >= 0"));
        });

        builder.Entity<RoomType>(type =>
        {
            type.HasIndex(t => new { t.HotelId, t.Name }).IsUnique();
            type.HasOne(t => t.Hotel).WithMany(h => h.RoomTypes)
                .HasForeignKey(t => t.HotelId).OnDelete(DeleteBehavior.Restrict);
            type.ToTable(t =>
            {
                t.HasCheckConstraint("CK_RoomTypes_Capacity", "[Capacity] > 0");
                t.HasCheckConstraint("CK_RoomTypes_BasePrice", "[BasePrice] >= 0");
            });
        });

        builder.Entity<SeasonalPrice>(price =>
        {
            price.Property(p => p.StartDate).HasColumnType("date");
            price.Property(p => p.EndDate).HasColumnType("date");
            price.ToTable(t => t.HasCheckConstraint("CK_SeasonalPrices_Dates", "[EndDate] >= [StartDate]"));
        });

        builder.Entity<Room>(room =>
        {
            room.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            room.HasIndex(r => new { r.HotelId, r.RoomNumber }).IsUnique();
            room.HasOne(r => r.Hotel).WithMany(h => h.Rooms)
                .HasForeignKey(r => r.HotelId).OnDelete(DeleteBehavior.Restrict);
            room.HasOne(r => r.RoomType).WithMany(t => t.Rooms)
                .HasForeignKey(r => r.RoomTypeId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureBooking(ModelBuilder builder)
    {
        builder.Entity<Reservation>(reservation =>
        {
            reservation.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            reservation.Property(r => r.CheckInDate).HasColumnType("date");
            reservation.Property(r => r.CheckOutDate).HasColumnType("date");
            reservation.HasIndex(r => r.Reference).IsUnique();
            reservation.HasIndex(r => new { r.CheckInDate, r.CheckOutDate });
            reservation.HasOne(r => r.Customer).WithMany(c => c.Reservations)
                .HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);
            reservation.ToTable(t =>
                t.HasCheckConstraint("CK_Reservations_Dates", "[CheckOutDate] > [CheckInDate]"));
        });

        builder.Entity<ReservationRoom>(line =>
        {
            line.HasIndex(l => new { l.ReservationId, l.RoomId }).IsUnique();
            line.HasOne(l => l.Room).WithMany(r => r.ReservationRooms)
                .HasForeignKey(l => l.RoomId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ServiceConsumption>(line =>
        {
            line.HasOne(l => l.Reservation).WithMany(r => r.ServiceConsumptions)
                .HasForeignKey(l => l.ReservationId).OnDelete(DeleteBehavior.Restrict);
            line.HasOne(l => l.HotelService).WithMany()
                .HasForeignKey(l => l.HotelServiceId).OnDelete(DeleteBehavior.Restrict);
            line.ToTable(t => t.HasCheckConstraint("CK_ServiceConsumptions_Quantity", "[Quantity] > 0"));
        });

        builder.Entity<Payment>(payment =>
        {
            payment.Property(p => p.Method).HasConversion<string>().HasMaxLength(20);
            payment.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            payment.HasOne(p => p.Reservation).WithMany(r => r.Payments)
                .HasForeignKey(p => p.ReservationId).OnDelete(DeleteBehavior.Restrict);
            payment.ToTable(t => t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0"));
        });

        builder.Entity<Invoice>(invoice =>
        {
            invoice.HasIndex(i => i.InvoiceNumber).IsUnique();
            invoice.HasOne(i => i.Reservation).WithOne(r => r.Invoice)
                .HasForeignKey<Invoice>(i => i.ReservationId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Review>(review =>
        {
            review.HasOne(r => r.Reservation).WithOne(r => r.Review)
                .HasForeignKey<Review>(r => r.ReservationId).OnDelete(DeleteBehavior.Restrict);
            review.HasOne(r => r.Customer).WithMany(c => c.Reviews)
                .HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);
            review.HasOne(r => r.Hotel).WithMany(h => h.Reviews)
                .HasForeignKey(r => r.HotelId).OnDelete(DeleteBehavior.Restrict);
            review.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5"));
        });
    }
}
