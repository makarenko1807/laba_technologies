
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Tests;

public class BookingTests
{
    [Fact]
    public void CreateBooking_FreeSeat_ReturnsCreated()
    {
        var service = new BookingService();

        var result = service.CreateBooking(1, "12");

        Assert.Equal(BookingStatus.Created, result.Status);
        Assert.NotNull(result.Booking);
        Assert.Equal(1, result.Booking.TripId);
        Assert.Equal("12", result.Booking.SeatId);
        Assert.Single(service.GetAllBookings());
    }

    [Fact]
    public void CreateBooking_SameSeat_ReturnsConflict()
    {
        var service = new BookingService();
        service.CreateBooking(1, "12");

        int bookingsBefore = service.GetAllBookings().Count;

        var result = service.CreateBooking(1, "12");

        Assert.Equal(BookingStatus.Conflict, result.Status);
        Assert.Null(result.Booking);
        Assert.Equal(bookingsBefore, service.GetAllBookings().Count);
    }

    [Fact]
    public void CreateBooking_SameSeatDifferentTrip_ReturnsCreated()
    {
        var service = new BookingService();
        service.CreateBooking(1, "12");

        var result = service.CreateBooking(2, "12");

        Assert.Equal(BookingStatus.Created, result.Status);
        Assert.Equal(2, result.Booking!.TripId);
        Assert.Equal(2, service.GetAllBookings().Count);
    }

    [Fact]
    public void CreateBooking_InvalidTripId_ReturnsInvalid()
    {
        var service = new BookingService();

        var result = service.CreateBooking(0, "12");

        Assert.Equal(BookingStatus.Invalid, result.Status);
        Assert.Null(result.Booking);
        Assert.Empty(service.GetAllBookings());
    }

    [Fact]
    public void CreateBooking_EmptySeatId_ReturnsInvalid()
    {
        var service = new BookingService();

        var result = service.CreateBooking(1, "");

        Assert.Equal(BookingStatus.Invalid, result.Status);
        Assert.Null(result.Booking);
        Assert.Empty(service.GetAllBookings());
    }
}

//доповнення лр4: тести пошуку рейсів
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
    [Fact]
    public void CancelBooking_ExistingActiveBooking_ReturnsCancelledAndFreesSeat()
    {
    var service = new BookingService();
    var created = service.CreateBooking(1, "1A");
    Assert.Equal(BookingStatus.Created, created.Status);

    var cancelled = service.CancelBooking(created.Booking!.Id);

    Assert.Equal(BookingStatus.Cancelled, cancelled.Status);
    Assert.Equal("Cancelled", cancelled.Booking!.Status);

    // Перевіряємо, що місце знову вільне і його можна забронювати
    var rebooked = service.CreateBooking(1, "1A");
    Assert.Equal(BookingStatus.Created, rebooked.Status);
    }

    [Fact]
    public void CancelBooking_AlreadyCancelledBooking_ReturnsAlreadyCancelled()
    {
    var service = new BookingService();
    var created = service.CreateBooking(1, "2B");
    service.CancelBooking(created.Booking!.Id);

    var secondCancel = service.CancelBooking(created.Booking!.Id);

    Assert.Equal(BookingStatus.AlreadyCancelled, secondCancel.Status);
    }
}
