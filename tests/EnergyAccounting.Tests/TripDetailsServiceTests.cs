
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Tests;

//доповнення лр7
public class TripDetailsServiceTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task GetDetailsAsync_ExistingTrip_ReturnsTripWithSeats()
    {
        await using var context = CreateContext();

        var trip = new Trip
        {
            Id = 1,
            FromCity = "Київ",
            ToCity = "Львів",
            DepartureAt = new DateTime(2026, 12, 20, 10, 0, 0),
            ArrivalAt = new DateTime(2026, 12, 20, 16, 0, 0),
            Stops = "Житомир, Рівне",
            Platform = "Платформа 1",
            Price = 650,
            Seats = new List<Seat>
            {
                new Seat
                {
                    SeatNumber = "1",
                    IsAvailable = true
                },
                new Seat
                {
                    SeatNumber = "2",
                    IsAvailable = false
                }
            }
        };

        context.Trips.Add(trip);
        await context.SaveChangesAsync();

        var service = new TripSearchService(context);

        var result = await service.GetDetailsAsync(1);

        Assert.NotNull(result);
        Assert.Equal("Київ", result.FromCity);
        Assert.Equal("Львів", result.ToCity);
        Assert.Equal(650, result.Price);
        Assert.Equal(2, result.Seats.Count);
    }

    [Fact]
    public async Task GetDetailsAsync_UnknownId_ReturnsNull()
    {
        await using var context = CreateContext();

        var service = new TripSearchService(context);

        var result = await service.GetDetailsAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetDetailsAsync_InvalidId_ReturnsNull()
    {
        await using var context = CreateContext();

        var service = new TripSearchService(context);

        var result = await service.GetDetailsAsync(0);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetDetailsAsync_TripWithBooking_LoadsBookingInformation()
    {
        await using var context = CreateContext();

        var trip = new Trip
        {
            Id = 1,
            FromCity = "Київ",
            ToCity = "Львів",
            DepartureAt = new DateTime(2026, 12, 20, 10, 0, 0),
            ArrivalAt = new DateTime(2026, 12, 20, 16, 0, 0),
            Stops = "Житомир",
            Platform = "Платформа 1",
            Price = 650,
            Seats = new List<Seat>
            {
                new Seat
                {
                    SeatNumber = "1",
                    IsAvailable = false,
                    Bookings = new List<Booking>
                    {
                        new Booking
                        {
                            Id = Guid.NewGuid(),
                            TripId = 1,
                            SeatId = "1",
                            CreatedAt = DateTime.UtcNow,
                            Status = BookingState.Active
                        }
                    }
                }
            }
        };

        context.Trips.Add(trip);
        await context.SaveChangesAsync();

        var service = new TripSearchService(context);

        var result = await service.GetDetailsAsync(1);

        Assert.NotNull(result);
        Assert.Single(result.Seats);
        Assert.Single(result.Seats[0].Bookings);
        Assert.Equal(
            BookingState.Active,
            result.Seats[0].Bookings[0].Status);
    }
}
