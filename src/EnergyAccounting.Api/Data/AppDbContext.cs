
using EnergyAccounting.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Api.Data;

//доповнення лр4
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Trip> Trips => Set<Trip>();

    public DbSet<Booking> Bookings => Set<Booking>();

    public DbSet<Seat> Seats => Set<Seat>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Trip>()
            .HasKey(trip => trip.Id);

        modelBuilder.Entity<Seat>()
            .HasKey(seat => seat.Id);

        modelBuilder.Entity<Booking>()
            .HasKey(booking => booking.Id);

        modelBuilder.Entity<Trip>()
            .HasMany(trip => trip.Seats)
            .WithOne(seat => seat.Trip)
            .HasForeignKey(seat => seat.TripId);
    }
}
