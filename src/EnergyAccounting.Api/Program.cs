
using EnergyAccounting.Api.Contracts;
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Repositories;
using EnergyAccounting.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// База даних користувачів
builder.Services.AddDbContext<AuthDbContext>(options =>
    options.UseSqlite(AuthDatabasePath.GetConnectionString()));

// Авторизація та ролі
builder.Services
    .AddIdentityApiEndpoints<IdentityUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AuthDbContext>();

builder.Services.AddAuthorization();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("WebClient", policy =>
    {
        policy.WithOrigins(
                "http://localhost:5155",
                "https://localhost:7245")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddOpenApi();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler =
        ReferenceHandler.IgnoreCycles;
});

// Основна база даних
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(DatabasePath.GetConnectionString()));

// Сервіси
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<BookingService>();

builder.Services.AddScoped<ITripRepository, TripRepository>();
builder.Services.AddScoped<ITripManagementService, TripManagementService>();

builder.Services.AddScoped<TripSearchService>();

var app = builder.Build();

app.UseCors("WebClient");

app.UseAuthentication();
app.UseAuthorization();

// Ініціалізація баз даних, ролей та адміністратора
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    await context.Database.EnsureCreatedAsync();
    await SeedData.InitializeAsync(context);

    var userIdColumnExists = await context.Database
        .SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM pragma_table_info('Bookings') WHERE name = 'UserId'")
        .SingleAsync();

    if (userIdColumnExists == 0)
    {
        await context.Database.ExecuteSqlRawAsync(
            "ALTER TABLE Bookings ADD COLUMN UserId TEXT NULL");
    }

    await context.Database.ExecuteSqlRawAsync(
        "CREATE INDEX IF NOT EXISTS IX_Bookings_UserId ON Bookings(UserId)");

    var authContext = scope.ServiceProvider
        .GetRequiredService<AuthDbContext>();

    await authContext.Database.EnsureCreatedAsync();

    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    string[] roles = { "Passenger", "Admin" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var roleResult = await roleManager.CreateAsync(
                new IdentityRole(role));

            if (!roleResult.Succeeded)
            {
                throw new Exception(
                    string.Join("; ",
                        roleResult.Errors.Select(e => e.Description)));
            }
        }
    }

    // Створення тестового адміністратора
    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<IdentityUser>>();

    const string adminEmail = "admin@energyaccounting.local";
    const string adminPassword = "Admin123!";

    var adminUser = await userManager.FindByEmailAsync(adminEmail);

    if (adminUser == null)
    {
        adminUser = new IdentityUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(
            adminUser,
            adminPassword);

        if (!createResult.Succeeded)
        {
            throw new Exception(
                string.Join("; ",
                    createResult.Errors.Select(e => e.Description)));
        }
    }

    if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
    {
        var roleResult = await userManager.AddToRoleAsync(
            adminUser, "Admin");

        if (!roleResult.Succeeded)
        {
            throw new Exception(
                string.Join("; ",
                    roleResult.Errors.Select(e => e.Description)));
        }
    }
}

// Авторизація користувачів
app.MapGroup("/api/auth")
    .MapIdentityApi<IdentityUser>();

// Призначення ролі пасажира після реєстрації
app.MapPost("/api/auth/assign-passenger", async (
    string email,
    UserManager<IdentityUser> userManager) =>
{
    var user = await userManager.FindByEmailAsync(email);

    if (user == null)
        return Results.NotFound();

    if (!await userManager.IsInRoleAsync(user, "Passenger"))
    {
        var result = await userManager.AddToRoleAsync(
            user, "Passenger");

        if (!result.Succeeded)
            return Results.BadRequest(result.Errors);
    }

    return Results.Ok(new
    {
        message = "Роль Passenger призначено."
    });
});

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
    ClaimsPrincipal user,
    BookingService bookingService) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

    if (string.IsNullOrEmpty(userId))
        return Results.Unauthorized();

    var result = await bookingService.CreateBookingAsync(
        request.TripId,
        request.SeatId,
        userId);

    if (result.Status == BookingStatus.Created)
    {
        return Results.Created(
            $"/api/bookings/{result.Booking!.Id}",
            result.Booking);
    }

    if (result.Status == BookingStatus.Conflict)
    {
        return Results.Conflict(new
        {
            message = result.Message
        });
    }

    return Results.BadRequest(new
    {
        message = result.Message
    });
})
.RequireAuthorization();

// Отримання бронювань користувача
app.MapGet("/api/bookings", async (
    ClaimsPrincipal user,
    BookingService bookingService) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

    if (string.IsNullOrEmpty(userId))
        return Results.Unauthorized();

    var bookings = await bookingService.GetUserBookingsAsync(userId);

    return Results.Ok(bookings);
})
.RequireAuthorization();

// Скасування бронювання
app.MapPost("/api/bookings/{id:guid}/cancel", async (
    Guid id,
    ClaimsPrincipal user,
    BookingService bookingService) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

    if (string.IsNullOrEmpty(userId))
        return Results.Unauthorized();

    var result = await bookingService.CancelBookingAsync(id, userId);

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
        return Results.NotFound(new
        {
            message = result.Message
        });
    }

    if (result.Status == BookingStatus.Conflict)
    {
        return Results.Conflict(new
        {
            message = result.Message
        });
    }

    return Results.BadRequest(new
    {
        message = result.Message
    });
})
.WithName("CancelBooking")
.RequireAuthorization();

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

// Детальна інформація про рейс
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

// Створення нового рейсу — тільки адміністратор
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
.WithName("CreateTrip")
.RequireAuthorization(policy =>
    policy.RequireRole("Admin"));

// Редагування рейсу — тільки адміністратор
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
.WithName("UpdateTrip")
.RequireAuthorization(policy =>
    policy.RequireRole("Admin"));

await app.RunAsync();
