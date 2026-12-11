
using System.Globalization;
using System.Text.Json.Serialization;
using EnergyAccounting.Api.Contracts;
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Services;
using EnergyAccounting.Api.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler =
        ReferenceHandler.IgnoreCycles;
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(DatabasePath.GetConnectionString()));

builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<BookingService>();

builder.Services.AddScoped<ITripRepository, TripRepository>();
builder.Services.AddScoped<ITripManagementService, TripManagementService>();

builder.Services.AddScoped<TripSearchService>();

var app = builder.Build();

// Створення бази даних та початкових даних
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    await context.Database.EnsureCreatedAsync();
    await SeedData.InitializeAsync(context);
}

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
        new WeatherForecast(
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();

    return forecast;
})
.WithName("GetWeatherForecast");

// Створення бронювання
app.MapPost("/api/bookings", async (
    BookingRequest request,
    BookingService bookingService) =>
{
    var result = await bookingService.CreateBookingAsync(
        request.TripId,
        request.SeatId);

    if (result.Status == BookingStatus.Created)
    {
        return Results.Created(
            $"/api/bookings/{result.Booking!.Id}",
            result.Booking);
    }

    if (result.Status == BookingStatus.Conflict)
    {
        return Results.Conflict(new { message = result.Message });
    }

    return Results.BadRequest(new { message = result.Message });
});

// Отримання всіх бронювань
app.MapGet("/api/bookings", async (
    BookingService bookingService) =>
{
    var bookings = await bookingService.GetAllBookingsAsync();
    return Results.Ok(bookings);
});

// Скасування бронювання
app.MapPost("/api/bookings/{id:guid}/cancel", async (
    Guid id,
    BookingService bookingService) =>
{
    var result = await bookingService.CancelBookingAsync(id);

    if (result.Status == BookingStatus.Cancelled)
    {
        return Results.Ok(new
        {
            message = result.Message,
            booking = result.Booking
        });
    }

    if (result.Status == BookingStatus.NotFound)
    {
        return Results.NotFound(new { message = result.Message });
    }

    if (result.Status == BookingStatus.Conflict)
    {
        return Results.Conflict(new { message = result.Message });
    }

    return Results.BadRequest(new { message = result.Message });
})
.WithName("CancelBooking");

// Пошук рейсів
app.MapGet("/api/trips", async (
    string? from,
    string? to,
    string? date,
    TripSearchService tripSearchService) =>
{
    DateOnly? searchDate = null;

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

//доповнення лр7: отримання детальної інформації про рейс
app.MapGet("/api/trips/{id:int}", async (
    int id,
    TripSearchService tripSearchService) =>
{
    if (id <= 0)
    {
        return Results.BadRequest(new
        {
            message = "ID рейсу має бути додатним числом."
        });
    }

    var trip = await tripSearchService.GetDetailsAsync(id);

    if (trip == null)
    {
        return Results.NotFound(new
        {
            message = "Рейс із таким ID не знайдено."
        });
    }

    var response = new TripDetailsResponse
    {
        Id = trip.Id,
        FromCity = trip.FromCity,
        ToCity = trip.ToCity,
        DepartureAt = trip.DepartureAt,
        ArrivalAt = trip.ArrivalAt,
        Stops = trip.Stops,
        Platform = trip.Platform,
        Price = trip.Price,
        TotalSeats = trip.Seats.Count,
        AvailableSeats = trip.Seats.Count(seat =>
            seat.IsAvailable &&
            !seat.Bookings.Any(booking =>
                booking.Status == BookingState.Active)),
        Seats = trip.Seats
            .OrderBy(seat => seat.SeatNumber)
            .Select(seat => new TripSeatResponse
            {
                SeatNumber = seat.SeatNumber,
                IsAvailable =
                    seat.IsAvailable &&
                    !seat.Bookings.Any(booking =>
                        booking.Status == BookingState.Active)
            })
            .ToList()
    };

    return Results.Ok(response);
})
.WithName("GetTripDetails");
// Створення нового рейсу
app.MapPost("/api/trips", async (
    UpsertTripRequest request,
    ITripManagementService tripService) =>
{
    var result = await tripService.CreateAsync(request);

    if (result.Status == TripManagementStatus.Created)
    {
        return Results.Created(
            $"/api/trips/{result.Trip!.Id}",
            result.Trip);
    }

    if (result.Status == TripManagementStatus.Invalid)
    {
        return Results.BadRequest(new
        {
            message = result.Message
        });
    }

    return Results.Problem(
        detail: result.Message,
        statusCode: 500);
})
.WithName("CreateTrip");

// Оновлення існуючого рейсу
app.MapPut("/api/trips/{id:int}", async (
    int id,
    UpsertTripRequest request,
    ITripManagementService tripService) =>
{
    var result = await tripService.UpdateAsync(id, request);

    if (result.Status == TripManagementStatus.Updated)
    {
        return Results.Ok(result.Trip);
    }

    if (result.Status == TripManagementStatus.NotFound)
    {
        return Results.NotFound(new
        {
            message = result.Message
        });
    }

    if (result.Status == TripManagementStatus.Invalid)
    {
        return Results.BadRequest(new
        {
            message = result.Message
        });
    }

    return Results.Problem(
        detail: result.Message,
        statusCode: 500);
})
.WithName("UpdateTrip");
app.Run();

record WeatherForecast(
    DateOnly Date,
    int TemperatureC,
    string? Summary)
{
    public int TemperatureF =>
        32 + (int)(TemperatureC / 0.5556);
}
