using System.Globalization;
using System.Text.Json.Serialization;
using EnergyAccounting.Api.Contracts;
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Services;
using EnergyAccounting.Api.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Налаштування OpenAPI
builder.Services.AddOpenApi();

// Ігнорування циклічних посилань EF Core під час серіалізації JSON
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

// Підключення бази даних SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(DatabasePath.GetConnectionString()));

// Реєстрація репозиторію та сервісів
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<TripSearchService>();

var app = builder.Build();

// Створення бази та додавання початкових даних
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    await context.Database.EnsureCreatedAsync();

    await SeedData.InitializeAsync(context);
}

// Налаштування OpenAPI
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Прогноз погоди
var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild",
    "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();

    return forecast;
})
.WithName("GetWeatherForecast");

// Створення бронювання через BookingService та Repository
app.MapPost("/api/bookings", async (
    BookingRequest request,
    BookingService bookingService) =>
{
    var result = await bookingService.CreateBookingAsync(
        request.TripId,
        request.SeatId);

    return result.Status switch
    {
        BookingStatus.Created => Results.Created(
            $"/api/bookings/{result.Booking!.Id}",
            result.Booking),

        BookingStatus.Conflict => Results.Conflict(new
        {
            message = result.Message
        }),

        BookingStatus.Invalid => Results.BadRequest(new
        {
            message = result.Message
        }),

        _ => Results.BadRequest()
    };
});

// Отримання всіх бронювань
app.MapGet("/api/bookings", async (
    BookingService bookingService) =>
{
    var bookings = await bookingService.GetAllBookingsAsync();

    return Results.Ok(bookings);
});

// Скасування бронювання (Учасник 3, Спринт S1)
app.MapPost("/api/bookings/{id:guid}/cancel", async (
    Guid id,
    BookingService bookingService) =>
{
    var result = await bookingService.CancelBookingAsync(id);

    return result.Status switch
    {
        BookingStatus.Cancelled => Results.Ok(new
        {
            message = result.Message,
            booking = result.Booking
        }),

        BookingStatus.NotFound => Results.NotFound(new
        {
            message = result.Message
        }),

        BookingStatus.Conflict => Results.Conflict(new
        {
            message = result.Message
        }),

        _ => Results.BadRequest(new
        {
            message = result.Message
        })
    };
})
.WithName("CancelBooking");

// Пошук автобусних рейсів
app.MapGet("/api/trips", async (
    string? from,
    string? to,
    string? date,
    TripSearchService tripSearchService) =>
{
    DateOnly? searchDate = null;

    // Перевірка формату дати
    if (!string.IsNullOrWhiteSpace(date))
    {
        if (!DateOnly.TryParseExact(
            date,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateOnly parsedDate))
        {
            return Results.BadRequest(new
            {
                message = "Неправильний формат дати. Використовуйте yyyy-MM-dd."
            });
        }

        searchDate = parsedDate;
    }

    var trips = await tripSearchService.SearchAsync(
        from,
        to,
        searchDate);

    // Перетворення моделей рейсів на DTO
    var response = trips.Select(trip => new TripResponse
    {
        Id = trip.Id,
        FromCity = trip.FromCity,
        ToCity = trip.ToCity,
        DepartureAt = trip.DepartureAt,
        ArrivalAt = trip.ArrivalAt,
        Stops = trip.Stops,
        Platform = trip.Platform,
        Price = trip.Price
    }).ToList();

    return Results.Ok(response);
})
.WithName("SearchTrips");

app.Run();

record WeatherForecast(
    DateOnly Date,
    int TemperatureC,
    string? Summary)
{
    public int TemperatureF =>
        32 + (int)(TemperatureC / 0.5556);
}