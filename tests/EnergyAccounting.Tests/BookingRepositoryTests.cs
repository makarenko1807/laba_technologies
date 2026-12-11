
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Tests;

public class BookingRepositoryTests
{
    [Fact]
    public async Task AddAsync_AndGetAllAsync_SaveBookingToSQLite()
    {
        // Створюємо SQLite-базу в оперативній пам'яті
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);

        await context.Database.EnsureCreatedAsync();

        // Додаємо рейс і місце, на які посилатиметься бронювання
        context.Trips.Add(new Trip
        {
            Id = 1,
            FromCity = "Київ",
            ToCity = "Львів",
            DepartureAt = new DateTime(2026, 12, 10, 8, 0, 0),
            ArrivalAt = new DateTime(2026, 12, 10, 14, 0, 0),
            Stops = "Житомир, Рівне",
            Platform = "Платформа 1",
            Price = 650
        });

        context.Seats.Add(new Seat
        {
            Id = 1,
            TripId = 1,
            SeatNumber = "1",
            IsAvailable = true
        });

        await context.SaveChangesAsync();

        // Створюємо репозиторій
        var repository = new BookingRepository(context);

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            TripId = 1,
            SeatId = "1",
            CreatedAt = DateTime.UtcNow,
            Status = BookingState.Active,
            UserId = "test-user-1"
        };

        var foundSeat = await repository.FindSeatAsync(1, "1");

        Assert.NotNull(foundSeat);
        Assert.True(foundSeat.IsAvailable);

        // Зберігаємо бронювання
        await repository.AddAsync(booking);

        // Перевіряємо пошук активного бронювання
        var foundBooking = await repository.FindActiveAsync(1, "1");

        Assert.NotNull(foundBooking);
        Assert.Equal(booking.Id, foundBooking.Id);
        Assert.Equal("1", foundBooking.SeatId);

        // Перевіряємо отримання всіх бронювань
        var bookings = await repository.GetByUserAsync("test-user-1");
        Assert.Single(bookings);
        Assert.Equal(1, bookings[0].TripId);
    }
}
