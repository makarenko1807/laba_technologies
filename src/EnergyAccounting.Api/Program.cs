
using System.Globalization;
using EnergyAccounting.Api.Contracts;
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Налаштування OpenAPI
builder.Services.AddOpenApi();

//доповнення лр4: підключення бази даних InMemory
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("EnergyAccountingDb"));

//доповнення лр4: реєстрація сервісу пошуку рейсів
builder.Services.AddScoped<TripSearchService>();

var app = builder.Build();

//доповнення лр4: створення бази та додавання початкових даних
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    await context.Database.EnsureCreatedAsync();

    await SeedData.InitializeAsync(context);
}

// Сервіс бронювання Учасника 1
var bookingService = new BookingService();

// Налаштування OpenAPI
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

//доповнення лр4:
// Вимикаємо автоматичне перенаправлення HTTP на HTTPS,
// оскільки консольний клієнт підключається до localhost:5100.
 // Для локальної демонстрації використовується HTTP.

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

// Наявна реалізація бронювання Учасника 1
app.MapPost("/api/bookings", (BookingRequest request) =>
{
    var result = bookingService.CreateBooking(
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

// Доповнення Учасника 3: скасування бронювання (UC-02)
app.MapPost("/api/bookings/{id}/cancel", (string id, AppDbContext db) =>
{
    if (!Guid.TryParse(id, out Guid bookingId))
    {
        return Results.BadRequest(new
        {
            message = "Некоректний формат ID бронювання (очікується GUID)."
        });
    }

    var result = bookingService.CancelBooking(bookingId, db);

    return result.Status switch
    {
        BookingStatus.Cancelled => Results.Ok(new
        {
            message = result.Message,
            booking = result.Booking
        }),

        BookingStatus.AlreadyCancelled => Results.BadRequest(new
        {
            message = result.Message
        }),

        BookingStatus.NotFound => Results.NotFound(new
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

//доповнення лр4: пошук автобусних рейсів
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
