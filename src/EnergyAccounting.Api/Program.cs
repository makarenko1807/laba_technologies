
using EnergyAccounting.Api.Contracts;
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Repositories;
using EnergyAccounting.Api.Services;
using EnergyAccounting.Api.Endpoints;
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

// Реєстрація сервісів
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<BookingService>();

builder.Services.AddScoped<ITripRepository, TripRepository>();
builder.Services.AddScoped<ITripManagementService, TripManagementService>();

builder.Services.AddScoped<TripSearchService>();

//доповнення v1.0 — сервіс email-сповіщень
builder.Services.AddScoped<EmailNotificationService>();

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

    //доповнення v1.0 — створення таблиці перевізників
    await context.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS Carriers (
            Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL,
            Phone TEXT NULL,
            Email TEXT NULL,
            IsActive INTEGER NOT NULL DEFAULT 1
        );
        """);

    //доповнення v1.0 — перевірка нових полів рейсу
    var tripTypeExists = await context.Database
        .SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM pragma_table_info('Trips') WHERE name = 'TripType'")
        .SingleAsync();

    if (tripTypeExists == 0)
    {
        await context.Database.ExecuteSqlRawAsync(
            "ALTER TABLE Trips ADD COLUMN TripType TEXT NOT NULL DEFAULT 'Local'");
    }

    var carrierIdExists = await context.Database
        .SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM pragma_table_info('Trips') WHERE name = 'CarrierId'")
        .SingleAsync();

    if (carrierIdExists == 0)
    {
        await context.Database.ExecuteSqlRawAsync(
            "ALTER TABLE Trips ADD COLUMN CarrierId INTEGER NULL");
    }

    var cancelledExists = await context.Database
        .SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM pragma_table_info('Trips') WHERE name = 'IsCancelled'")
        .SingleAsync();

    if (cancelledExists == 0)
    {
        await context.Database.ExecuteSqlRawAsync(
            "ALTER TABLE Trips ADD COLUMN IsCancelled INTEGER NOT NULL DEFAULT 0");
    }

    //доповнення v1.0 — створення таблиці сповіщень
    await context.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS Notifications (
            Id TEXT NOT NULL PRIMARY KEY,
            UserId TEXT NOT NULL,
            TripId INTEGER NULL,
            Title TEXT NOT NULL,
            Message TEXT NOT NULL,
            CreatedAt TEXT NOT NULL,
            IsRead INTEGER NOT NULL DEFAULT 0
        );
        """);

    await context.Database.ExecuteSqlRawAsync("""
        CREATE INDEX IF NOT EXISTS IX_Notifications_UserId_CreatedAt
        ON Notifications (UserId, CreatedAt);
        """);

    await SeedData.InitializeAsync(context);

    // Перевірка поля UserId у бронюваннях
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

    // База даних авторизації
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
// Отримання інформації про поточного користувача
app.MapGet("/api/auth/me", async (
    ClaimsPrincipal principal,
    UserManager<IdentityUser> userManager) =>
{
    var user = await userManager.GetUserAsync(principal);

    if (user == null)
        return Results.Unauthorized();

    var roles = await userManager.GetRolesAsync(user);

    return Results.Ok(new
    {
        email = user.Email,
        roles = roles
    });
})
.RequireAuthorization();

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

// OpenAPI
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

//доповнення v1.0 — створення бронювання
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

// Спільне бронювання маршруту з пересадкою
app.MapPost("/api/bookings/transfer", async (
    TransferBookingRequest request,
    ClaimsPrincipal user,
    AppDbContext db) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

    if (string.IsNullOrWhiteSpace(userId))
        return Results.Unauthorized();

    if (request.FirstTripId <= 0 ||
        request.SecondTripId <= 0 ||
        request.FirstTripId == request.SecondTripId ||
        string.IsNullOrWhiteSpace(request.FirstSeatId) ||
        string.IsNullOrWhiteSpace(request.SecondSeatId))
    {
        return Results.BadRequest(new
        {
            message = "Некоректні дані бронювання пересадки."
        });
    }


    string firstSeatId = request.FirstSeatId.Trim();
    string secondSeatId = request.SecondSeatId.Trim();

    // Перевірка існування рейсів
    var firstTrip = await db.Trips
        .AsNoTracking()
        .FirstOrDefaultAsync(t =>
            t.Id == request.FirstTripId &&
            !t.IsCancelled);

    var secondTrip = await db.Trips
        .AsNoTracking()
        .FirstOrDefaultAsync(t =>
            t.Id == request.SecondTripId &&
            !t.IsCancelled);

    if (firstTrip == null || secondTrip == null)
    {
        return Results.BadRequest(new
        {
            message = "Один із рейсів не знайдено або його скасовано."
        });
    }

    // Перевірка міста пересадки
    if (!firstTrip.ToCity.Equals(
            secondTrip.FromCity,
            StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest(new
        {
            message = "Рейси не утворюють маршрут із пересадкою."
        });
    }

    // Перевірка часу між рейсами
    TimeSpan transferWaiting =
        secondTrip.DepartureAt - firstTrip.ArrivalAt;

    if (transferWaiting < TimeSpan.FromMinutes(30) ||
        transferWaiting > TimeSpan.FromHours(8))
    {
        return Results.BadRequest(new
        {
            message = "Час очікування між рейсами має становити від 30 хвилин до 8 годин."
        });
    }

    await using var transaction =
        await db.Database.BeginTransactionAsync();


    var firstSeat = await db.Seats
        .Include(s => s.Bookings)
        .FirstOrDefaultAsync(s =>
            s.TripId == request.FirstTripId &&
            s.SeatNumber == firstSeatId);

    var secondSeat = await db.Seats
        .Include(s => s.Bookings)
        .FirstOrDefaultAsync(s =>
            s.TripId == request.SecondTripId &&
            s.SeatNumber == secondSeatId);

    if (firstSeat == null || secondSeat == null ||
        !firstSeat.IsAvailable || !secondSeat.IsAvailable)
    {
        return Results.Conflict(new
        {
            message = "Одне з вибраних місць недоступне."
        });
    }

    bool firstAlreadyBooked = firstSeat.Bookings.Any(b =>
        b.Status == BookingState.Active);

    bool secondAlreadyBooked = secondSeat.Bookings.Any(b =>
        b.Status == BookingState.Active);

    if (firstAlreadyBooked || secondAlreadyBooked)
    {
        return Results.Conflict(new
        {
            message = "Одне з вибраних місць уже заброньоване."
        });
    }

    var firstBooking = new Booking
    {
        Id = Guid.NewGuid(),
        TripId = request.FirstTripId,
        SeatId = firstSeatId,
        UserId = userId,
        Status = BookingState.Active,
        CreatedAt = DateTime.UtcNow
    };

    var secondBooking = new Booking
    {
        Id = Guid.NewGuid(),
        TripId = request.SecondTripId,
        SeatId = secondSeatId,
        UserId = userId,
        Status = BookingState.Active,
        CreatedAt = DateTime.UtcNow
    };

    db.Bookings.AddRange(firstBooking, secondBooking);

    try
    {
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
    catch (DbUpdateException)
    {
        await transaction.RollbackAsync();

        return Results.Conflict(new
        {
            message = "Не вдалося забронювати обидва місця. Можливо, одне з них уже зайняте."
        });
    }

    return Results.Created(
        "/api/bookings",
        new
        {
            message = "Обидва рейси маршруту успішно заброньовано.",
            bookings = new[]
            {
                firstBooking,
                secondBooking
            }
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

//доповнення v1.0 — пошук рейсів із фільтрами
app.MapGet("/api/trips", async (
    string? from,
    string? to,
    string? date,
    string? type,
    decimal? minPrice,
    decimal? maxPrice,
    string? sort,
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

    if (minPrice < 0 || maxPrice < 0)
    {
        return Results.BadRequest(new
        {
            message = "Ціна не може бути від'ємною."
        });
    }

    if (minPrice.HasValue &&
        maxPrice.HasValue &&
        minPrice.Value > maxPrice.Value)
    {
        return Results.BadRequest(new
        {
            message = "Мінімальна ціна не може бути більшою за максимальну."
        });
    }

    if (!string.IsNullOrWhiteSpace(type) &&
        type != "Local" &&
        type != "International")
    {
        return Results.BadRequest(new
        {
            message = "Невідомий тип рейсу."
        });
    }

    var trips = await tripSearchService.SearchAsync(
        from,
        to,
        searchDate,
        type,
        minPrice,
        maxPrice,
        sort);

    var response = trips.Select(trip => new TripResponse
    {
        Id = trip.Id,
        FromCity = trip.FromCity,
        ToCity = trip.ToCity,
        DepartureAt = trip.DepartureAt,
        ArrivalAt = trip.ArrivalAt,
        Stops = trip.Stops,
        Platform = trip.Platform,
        Price = trip.Price,
        TripType = trip.TripType,
        CarrierId = trip.CarrierId,
        CarrierName = trip.Carrier?.Name,
        IsCancelled = trip.IsCancelled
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

    if (trip == null || trip.IsCancelled)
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
        TripType = trip.TripType,
        CarrierId = trip.CarrierId,
        CarrierName = trip.Carrier?.Name,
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


// Пошук прямих маршрутів та маршрутів із пересадками
app.MapGet("/api/journeys", async (
    string from,
    string to,
    string date,
    string? type,
    decimal? minPrice,
    decimal? maxPrice,
    string? sort,
    AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(from) ||
        string.IsNullOrWhiteSpace(to))
    {
        return Results.BadRequest(new
        {
            message = "Вкажіть міста відправлення та прибуття."
        });
    }

    if (!DateOnly.TryParseExact(
        date,
        "yyyy-MM-dd",
        CultureInfo.InvariantCulture,
        DateTimeStyles.None,
        out DateOnly selectedDate))
    {
        return Results.BadRequest(new
        {
            message = "Неправильний формат дати. Використовуйте yyyy-MM-dd."
        });
    }

    if (!string.IsNullOrWhiteSpace(type) &&
        type != "Local" &&
        type != "International")
    {
        return Results.BadRequest(new
        {
            message = "Невідомий тип рейсу."
        });
    }

    if (minPrice < 0 || maxPrice < 0 ||
        (minPrice.HasValue && maxPrice.HasValue &&
         minPrice.Value > maxPrice.Value))
    {
        return Results.BadRequest(new
        {
            message = "Перевірте діапазон ціни."
        });
    }

    DateTime start = selectedDate.ToDateTime(TimeOnly.MinValue);
    DateTime nextDay = start.AddDays(1);
    DateTime end = start.AddDays(2);

    var trips = await db.Trips
        .AsNoTracking()
        .Where(t =>
            !t.IsCancelled &&
            t.DepartureAt >= start &&
            t.DepartureAt < end &&
            (type == null || t.TripType == type))
        .Include(t => t.Seats)
            .ThenInclude(s => s.Bookings)
        .Include(t => t.Carrier)
        .OrderBy(t => t.DepartureAt)
        .ToListAsync();

    // Прямі рейси залишаються тільки на вибрану дату
    var directTrips = trips
        .Where(t =>
            t.DepartureAt < nextDay &&
            t.FromCity.Equals(
                from.Trim(),
                StringComparison.OrdinalIgnoreCase) &&
            t.ToCity.Equals(
                to.Trim(),
                StringComparison.OrdinalIgnoreCase))
            .Select(t => new
        {
            type = "direct",
            totalPrice = t.Price,
            legs = new[]
            {
                new
                {
                    tripId = t.Id,
                    fromCity = t.FromCity,
                    toCity = t.ToCity,
                    departureAt = t.DepartureAt,
                    arrivalAt = t.ArrivalAt,
                    price = t.Price,
                    platform = t.Platform,
                    carrierName = t.Carrier?.Name,
                    availableSeats = t.Seats.Count(s =>
                        s.IsAvailable &&
                        !s.Bookings.Any(b =>
                            b.Status == BookingState.Active))
                }
            }
        })
        .Where(j =>
            (!minPrice.HasValue || j.totalPrice >= minPrice.Value) &&
            (!maxPrice.HasValue || j.totalPrice <= maxPrice.Value))
        .ToList();

    var transferTrips = new List<(
        DateTime DepartureAt,
        DateTime ArrivalAt,
        decimal TotalPrice,
        object Value)>();

    var firstLegs = trips.Where(t =>
        t.DepartureAt < nextDay &&
        t.FromCity.Equals(
            from.Trim(),
            StringComparison.OrdinalIgnoreCase));

    var secondLegs = trips.Where(t =>
        t.ToCity.Equals(
            to.Trim(),
            StringComparison.OrdinalIgnoreCase));

    foreach (var first in firstLegs)
    {
        foreach (var second in secondLegs)
        {
            if (first.Id == second.Id)
                continue;

            if (!first.ToCity.Equals(
                second.FromCity,
                StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            TimeSpan waitingTime =
                second.DepartureAt - first.ArrivalAt;

            if (waitingTime < TimeSpan.FromMinutes(30) ||
                waitingTime > TimeSpan.FromHours(8))
            {
                continue;
            }

            decimal totalPrice = first.Price + second.Price;

            if (minPrice.HasValue &&
                totalPrice < minPrice.Value)
                continue;

            if (maxPrice.HasValue &&
                totalPrice > maxPrice.Value)
                continue;

            int firstAvailable = first.Seats.Count(s =>
                s.IsAvailable &&
                !s.Bookings.Any(b =>
                    b.Status == BookingState.Active));

            int secondAvailable = second.Seats.Count(s =>
                s.IsAvailable &&
                !s.Bookings.Any(b =>
                    b.Status == BookingState.Active));

            if (firstAvailable == 0 || secondAvailable == 0)
                continue;

            var journey = new
            {
                type = "transfer",
                transferCity = first.ToCity,
                waitingMinutes = (int)waitingTime.TotalMinutes,
                totalPrice,
                legs = new[]
                {
                    new
                    {
                        tripId = first.Id,
                        fromCity = first.FromCity,
                        toCity = first.ToCity,
                        departureAt = first.DepartureAt,
                        arrivalAt = first.ArrivalAt,
                        price = first.Price,
                        platform = first.Platform,
                        carrierName = first.Carrier?.Name,
                        availableSeats = firstAvailable
                    },
                    new
                    {
                        tripId = second.Id,
                        fromCity = second.FromCity,
                        toCity = second.ToCity,
                        departureAt = second.DepartureAt,
                        arrivalAt = second.ArrivalAt,
                        price = second.Price,
                        platform = second.Platform,
                        carrierName = second.Carrier?.Name,
                        availableSeats = secondAvailable
                    }
                }
            };

            transferTrips.Add((
                first.DepartureAt,
                second.ArrivalAt,
                totalPrice,
                journey));
        }
    }

    var orderedTransfers = sort?.ToLowerInvariant() switch
    {
        "price" => transferTrips.OrderBy(x => x.TotalPrice),
        "price-desc" => transferTrips.OrderByDescending(x => x.TotalPrice),
        "arrival" => transferTrips.OrderBy(x => x.ArrivalAt),
        _ => transferTrips.OrderBy(x => x.DepartureAt)
    };

    return Results.Ok(new
    {
        direct = directTrips,
        transfers = orderedTransfers.Select(x => x.Value).ToList()
    });
})
.WithName("SearchJourneys");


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

//доповнення v1.0 — редагування рейсу та сповіщення пасажирів
app.MapPut("/api/trips/{id:int}", async (
    int id,
    UpsertTripRequest request,
    ITripManagementService tripService,
    AppDbContext db,
    UserManager<IdentityUser> userManager,
    EmailNotificationService emailService) =>
{
    var oldTrip = await db.Trips
        .AsNoTracking()
        .Include(t => t.Bookings)
        .FirstOrDefaultAsync(t => t.Id == id);

    if (oldTrip == null)
    {
        return Results.NotFound(new
        {
            message = "Рейс із таким ID не знайдено."
        });
    }

    bool changed =
        oldTrip.FromCity != request.FromCity?.Trim() ||
        oldTrip.ToCity != request.ToCity?.Trim() ||
        oldTrip.DepartureAt != request.DepartureAt ||
        oldTrip.ArrivalAt != request.ArrivalAt ||
        oldTrip.Price != request.Price ||
        oldTrip.Platform != request.Platform?.Trim() ||
        oldTrip.Stops != request.Stops?.Trim() ||
        oldTrip.TripType != request.TripType ||
        oldTrip.CarrierId != request.CarrierId;

    var result = await tripService.UpdateAsync(id, request);

    if (result.Status == TripManagementStatus.Updated)
    {
        int notified = 0;

        if (changed)
        {
            var passengerIds = oldTrip.Bookings
                .Where(b =>
                    b.Status == BookingState.Active &&
                    b.UserId != null)
                .Select(b => b.UserId!)
                .Distinct()
                .ToList();

            foreach (string userId in passengerIds)
            {
                string message =
                    $"Інформацію про рейс {oldTrip.FromCity} — {oldTrip.ToCity} змінено. " +
                    "Перевірте актуальні дані свого бронювання.";

                db.Notifications.Add(new PassengerNotification
                {
                    UserId = userId,
                    TripId = id,
                    Title = "Зміни у рейсі",
                    Message = message,
                    CreatedAt = DateTime.UtcNow
                });

                var passenger =
                    await userManager.FindByIdAsync(userId);

                if (!string.IsNullOrWhiteSpace(passenger?.Email))
                {
                    try
                    {
                        await emailService.SendAsync(
                            passenger.Email,
                            "Зміни у рейсі",
                            message);
                    }
                    catch
                    {
                        // Помилка email не скасовує внутрішнє сповіщення.
                    }
                }

                notified++;
            }

            await db.SaveChangesAsync();
        }

        return Results.Ok(new
        {
            trip = result.Trip,
            notified,
            message = "Рейс успішно оновлено."
        });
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

//доповнення v1.0 — кабінет, сповіщення та адміністрування
app.MapAdminEndpoints();

await app.RunAsync();
