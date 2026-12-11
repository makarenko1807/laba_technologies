
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Services;
using EnergyAccounting.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Tests;

public class BookingTests
{
    private const string TestUserId = "test-user-1";

    private static InMemoryBookingRepository CreateRepository()
    {
        return new InMemoryBookingRepository(new List<Seat>
        {
            new Seat
            {
                Id = 1,
                TripId = 1,
                SeatNumber = "1",
                IsAvailable = true
            },
            new Seat
            {
                Id = 2,
                TripId = 1,
                SeatNumber = "2",
                IsAvailable = true
            },
            new Seat
            {
                Id = 3,
                TripId = 1,
                SeatNumber = "3",
                IsAvailable = false
            },
            new Seat
            {
                Id = 4,
                TripId = 2,
                SeatNumber = "1",
                IsAvailable = true
            }
        });
    }

    [Fact]
    public async Task CreateBooking_FreeSeat_ReturnsCreated()
    {
        var repository = CreateRepository();
        var service = new BookingService(repository);

        var result = await service.CreateBookingAsync(1, "1", TestUserId);

        Assert.Equal(BookingStatus.Created, result.Status);
        Assert.NotNull(result.Booking);
        Assert.Equal(1, result.Booking.TripId);
        Assert.Equal("1", result.Booking.SeatId);

        var bookings = await service.GetUserBookingsAsync(TestUserId);
        Assert.Single(bookings);
    }

    [Fact]
    public async Task CreateBooking_SameSeat_ReturnsConflict()
    {
        var repository = CreateRepository();
        var service = new BookingService(repository);

        await service.CreateBookingAsync(1, "1", TestUserId);

        var result = await service.CreateBookingAsync(1, "1", TestUserId);

        Assert.Equal(BookingStatus.Conflict, result.Status);
        Assert.Null(result.Booking);

        var bookings = await service.GetUserBookingsAsync(TestUserId);
        Assert.Single(bookings);
    }

    [Fact]
    public async Task CreateBooking_SameSeatDifferentTrip_ReturnsCreated()
    {
        var repository = CreateRepository();
        var service = new BookingService(repository);

        await service.CreateBookingAsync(1, "1", TestUserId);

        var result = await service.CreateBookingAsync(2, "1", TestUserId);

        Assert.Equal(BookingStatus.Created, result.Status);
        Assert.NotNull(result.Booking);
        Assert.Equal(2, result.Booking.TripId);

        var bookings = await service.GetUserBookingsAsync(TestUserId);
        Assert.Equal(2, bookings.Count);
    }

    [Fact]
    public async Task CreateBooking_InvalidTripId_ReturnsInvalid()
    {
        var repository = CreateRepository();
        var service = new BookingService(repository);

        var result = await service.CreateBookingAsync(0, "1", TestUserId);

        Assert.Equal(BookingStatus.Invalid, result.Status);
        Assert.Null(result.Booking);

        var bookings = await service.GetUserBookingsAsync(TestUserId);
        Assert.Empty(bookings);
    }

    [Fact]
    public async Task CreateBooking_EmptySeatId_ReturnsInvalid()
    {
        var repository = CreateRepository();
        var service = new BookingService(repository);

        var result = await service.CreateBookingAsync(1, "", TestUserId);

        Assert.Equal(BookingStatus.Invalid, result.Status);
        Assert.Null(result.Booking);

        var bookings = await service.GetUserBookingsAsync(TestUserId);
        Assert.Empty(bookings);
    }

    [Fact]
    public async Task CreateBooking_NonExistingSeat_ReturnsInvalid()
    {
        var repository = CreateRepository();
        var service = new BookingService(repository);

        var result = await service.CreateBookingAsync(1, "99", TestUserId);

        Assert.Equal(BookingStatus.Invalid, result.Status);
        Assert.Null(result.Booking);
    }

    [Fact]
    public async Task CreateBooking_UnavailableSeat_ReturnsInvalid()
    {
        var repository = CreateRepository();
        var service = new BookingService(repository);

        var result = await service.CreateBookingAsync(1, "3", TestUserId);

        Assert.Equal(BookingStatus.Invalid, result.Status);
        Assert.Null(result.Booking);
    }

    // Тести скасування бронювання
    [Fact]
    public async Task CancelBookingAsync_ActiveBooking_CancelsAndFreesSeat()
    {
        var repository = CreateRepository();
        var service = new BookingService(repository);

        var created = await service.CreateBookingAsync(1, "1", TestUserId);
        Assert.Equal(BookingStatus.Created, created.Status);

        var cancelled = await service.CancelBookingAsync(
            created.Booking!.Id,
            TestUserId);

        Assert.Equal(BookingStatus.Cancelled, cancelled.Status);
        Assert.Equal(BookingState.Cancelled, cancelled.Booking!.Status);
        Assert.NotNull(cancelled.Booking.CancelledAt);

        // Перевіряємо, що місце знову доступне
        var rebooked = await service.CreateBookingAsync(1, "1", TestUserId);
        Assert.Equal(BookingStatus.Created, rebooked.Status);
    }

    [Fact]
    public async Task CancelBookingAsync_AlreadyCancelled_ReturnsConflict()
    {
        var repository = CreateRepository();
        var service = new BookingService(repository);

        var created = await service.CreateBookingAsync(1, "1", TestUserId);

        await service.CancelBookingAsync(created.Booking!.Id, TestUserId);

        var secondAttempt = await service.CancelBookingAsync(
            created.Booking!.Id,
            TestUserId);

        Assert.Equal(BookingStatus.Conflict, secondAttempt.Status);
    }
}

// Тести пошуку рейсів
public class TripSearchTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task SearchAsync_ExistingRoute_ReturnsTrips()
    {
        await using var context = CreateContext();

        DateTime departure = new DateTime(2026, 12, 3, 8, 0, 0);

        context.Trips.Add(new Trip
        {
            Id = 1,
            FromCity = "Київ",
            ToCity = "Львів",
            DepartureAt = departure,
            ArrivalAt = departure.AddHours(6),
            Stops = "Житомир, Рівне",
            Platform = "Платформа 1",
            Price = 650
        });

        await context.SaveChangesAsync();

        var service = new TripSearchService(context);

        var result = await service.SearchAsync(
            "Київ",
            "Львів",
            new DateOnly(2026, 12, 3));

        Assert.Single(result);
        Assert.Equal("Київ", result[0].FromCity);
        Assert.Equal("Львів", result[0].ToCity);
    }

    [Fact]
    public async Task SearchAsync_NonExistingRoute_ReturnsEmptyList()
    {
        await using var context = CreateContext();

        context.Trips.Add(new Trip
        {
            Id = 1,
            FromCity = "Київ",
            ToCity = "Львів",
            DepartureAt = new DateTime(2026, 12, 3, 8, 0, 0),
            ArrivalAt = new DateTime(2026, 12, 3, 14, 0, 0),
            Stops = "Житомир, Рівне",
            Platform = "Платформа 1",
            Price = 650
        });

        await context.SaveChangesAsync();

        var service = new TripSearchService(context);

        var result = await service.SearchAsync(
            "Одеса",
            "Харків",
            new DateOnly(2026, 12, 3));

        Assert.Empty(result);
    }
}
