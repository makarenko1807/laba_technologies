
using EnergyAccounting.Api.Contracts;
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Repositories;
using EnergyAccounting.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Tests;

public class TripManagementServiceTests
{
    private static UpsertTripRequest ValidRequest()
    {
        return new UpsertTripRequest
        {
            FromCity = "Київ",
            ToCity = "Львів",
            DepartureAt = new DateTime(2026, 12, 20, 10, 0, 0),
            ArrivalAt = new DateTime(2026, 12, 20, 16, 0, 0),
            Stops = "Житомир, Рівне",
            Platform = "Платформа 1",
            Price = 650,
            SeatNumbers = new List<string>
            {
                "1", "2", "3"
            }
        };
    }

    private static async Task<(
        SqliteConnection Connection,
        AppDbContext Context)> CreateContextAsync()
    {
        var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options =
            new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;

        var context = new AppDbContext(options);

        await context.Database.EnsureCreatedAsync();

        return (connection, context);
    }

    [Fact]
    public async Task CreateTrip_ValidRequest_SavesTripAndSeats()
    {
        var (connection, context) = await CreateContextAsync();

        try
        {
            var repository = new TripRepository(context);
            var service = new TripManagementService(
                context, repository);

            var result = await service.CreateAsync(ValidRequest());

            Assert.Equal(
                TripManagementStatus.Created,
                result.Status);

            Assert.NotNull(result.Trip);

            Assert.Equal(
                3,
                await context.Seats.CountAsync());

            Assert.Equal(
                1,
                await context.Trips.CountAsync());
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateTrip_InvalidRequest_DoesNotSaveTrip()
    {
        var (connection, context) = await CreateContextAsync();

        try
        {
            var repository = new TripRepository(context);
            var service = new TripManagementService(
                context, repository);

            var request = ValidRequest();
            request.ToCity = "Київ";

            var result = await service.CreateAsync(request);

            Assert.Equal(
                TripManagementStatus.Invalid,
                result.Status);

            Assert.Equal(
                0,
                await context.Trips.CountAsync());
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateTrip_SeatInsertRejected_RollsBackEverything()
    {
        var (connection, context) = await CreateContextAsync();

        try
        {
            // Контрольована відмова під час створення місця.
            await context.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER test_reject_detail
                BEFORE INSERT ON Seats
                BEGIN
                    SELECT RAISE(ABORT, 'Test rejection');
                END;
                """);

            var repository = new TripRepository(context);
            var service = new TripManagementService(
                context, repository);

            var result = await service.CreateAsync(ValidRequest());

            Assert.Equal(
                TripManagementStatus.Failed,
                result.Status);

            // Перевіряємо, що транзакція відкотила
            // і рейс, і пов'язані місця.
            Assert.Equal(
                0,
                await context.Trips.CountAsync());

            Assert.Equal(
                0,
                await context.Seats.CountAsync());
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task UpdateTrip_ExistingTrip_ChangesData()
    {
        var (connection, context) = await CreateContextAsync();

        try
        {
            var repository = new TripRepository(context);
            var service = new TripManagementService(
                context, repository);

            var created = await service.CreateAsync(ValidRequest());

            int tripId = created.Trip!.Id;

            var update = ValidRequest();
            update.ToCity = "Одеса";
            update.Price = 800;
            update.SeatNumbers = new List<string>();

            var result = await service.UpdateAsync(
                tripId, update);

            Assert.Equal(
                TripManagementStatus.Updated,
                result.Status);

            var saved = await context.Trips
                .AsNoTracking()
                .FirstAsync(t => t.Id == tripId);

            Assert.Equal("Одеса", saved.ToCity);
            Assert.Equal(800, saved.Price);

            Assert.Equal(
                3,
                await context.Seats.CountAsync());
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task UpdateTrip_UnknownId_ReturnsNotFound()
    {
        var (connection, context) = await CreateContextAsync();

        try
        {
            var repository = new TripRepository(context);
            var service = new TripManagementService(
                context, repository);

            var result = await service.UpdateAsync(
                999, ValidRequest());

            Assert.Equal(
                TripManagementStatus.NotFound,
                result.Status);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
