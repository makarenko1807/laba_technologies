
using EnergyAccounting.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Trip> Trips => Set<Trip>();

    public DbSet<Seat> Seats => Set<Seat>();

    public DbSet<Booking> Bookings => Set<Booking>();

    public DbSet<PassengerNotification> Notifications =>
        Set<PassengerNotification>();

    public DbSet<Carrier> Carriers => Set<Carrier>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Trip>(entity =>
        {
            entity.HasKey(trip => trip.Id);

            entity.Property(trip => trip.FromCity)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(trip => trip.ToCity)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(trip => trip.Stops)
                .HasMaxLength(500);

            entity.Property(trip => trip.Platform)
                .HasMaxLength(100);

            entity.Property(trip => trip.Price)
                .HasPrecision(10, 2);

            entity.Property(trip => trip.TripType)
                .HasMaxLength(20)
                .HasDefaultValue("Local");

            entity.HasOne(trip => trip.Carrier)
                .WithMany(carrier => carrier.Trips)
                .HasForeignKey(trip => trip.CarrierId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(trip => trip.TripType);

            entity.HasIndex(trip => new
            {
                trip.FromCity,
                trip.ToCity,
                trip.DepartureAt
            });
        });

        modelBuilder.Entity<Seat>(entity =>
        {
            entity.HasKey(seat => seat.Id);

            entity.Property(seat => seat.SeatNumber)
                .IsRequired()
                .HasMaxLength(10);

            entity.HasAlternateKey(seat => new
            {
                seat.TripId,
                seat.SeatNumber
            });

            entity.HasOne(seat => seat.Trip)
                .WithMany(trip => trip.Seats)
                .HasForeignKey(seat => seat.TripId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(booking => booking.Id);

            entity.Property(booking => booking.UserId)
                .HasMaxLength(450);

            entity.HasIndex(booking => booking.UserId);

            entity.Property(booking => booking.SeatId)
                .IsRequired()
                .HasMaxLength(10);

            entity.Property(booking => booking.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(booking => booking.CreatedAt)
                .IsRequired();

            entity.HasOne(booking => booking.Trip)
                .WithMany(trip => trip.Bookings)
                .HasForeignKey(booking => booking.TripId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(booking => booking.Seat)
                .WithMany(seat => seat.Bookings)
                .HasForeignKey(booking => new
                {
                    booking.TripId,
                    booking.SeatId
                })
                .HasPrincipalKey(seat => new
                {
                    seat.TripId,
                    seat.SeatNumber
                })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(booking => new
            {
                booking.TripId,
                booking.CreatedAt
            });

            entity.HasIndex(booking => new
            {
                booking.TripId,
                booking.SeatId
            })
            .IsUnique()
            .HasFilter("\"Status\" = 'Active'");
        });

        modelBuilder.Entity<PassengerNotification>(entity =>
        {
            entity.HasKey(notification => notification.Id);

            entity.Property(notification => notification.UserId)
                .IsRequired()
                .HasMaxLength(450);

            entity.Property(notification => notification.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(notification => notification.Message)
                .IsRequired()
                .HasMaxLength(2000);

            entity.Property(notification => notification.CreatedAt)
                .IsRequired();

            entity.HasIndex(notification => new
            {
                notification.UserId,
                notification.CreatedAt
            });
        });
    }
}
