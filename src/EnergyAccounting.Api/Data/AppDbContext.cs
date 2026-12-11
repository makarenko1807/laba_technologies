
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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Таблиця рейсів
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

            entity.HasIndex(trip => new
            {
                trip.FromCity,
                trip.ToCity,
                trip.DepartureAt
            });
        });

        // Таблиця місць
        modelBuilder.Entity<Seat>(entity =>
        {
            entity.HasKey(seat => seat.Id);

            entity.Property(seat => seat.SeatNumber)
                .IsRequired()
                .HasMaxLength(10);

            // Номер місця має бути унікальним у межах одного рейсу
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

        // Таблиця бронювань
        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(booking => booking.Id);
            entity.Property(booking => booking.UserId)
    .HasMaxLength(450);

            entity.HasIndex(booking => booking.UserId);
            entity.Property(booking => booking.SeatId)
                .IsRequired()
                .HasMaxLength(10);

            // Статус зберігається в базі як текст
            entity.Property(booking => booking.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(booking => booking.CreatedAt)
                .IsRequired();

            // Бронювання належить одному рейсу
            entity.HasOne(booking => booking.Trip)
                .WithMany(trip => trip.Bookings)
                .HasForeignKey(booking => booking.TripId)
                .OnDelete(DeleteBehavior.Restrict);

            // Бронювання посилається на місце цього самого рейсу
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

            // Індекс для пошуку бронювань за рейсом і датою
            entity.HasIndex(booking => new
            {
                booking.TripId,
                booking.CreatedAt
            });

            // Одне місце не може мати два активні бронювання
            // Скасовані бронювання залишаються в історії
            entity.HasIndex(booking => new
            {
                booking.TripId,
                booking.SeatId
            })
            .IsUnique()
            .HasFilter("\"Status\" = 'Active'");
        });
    }
}
