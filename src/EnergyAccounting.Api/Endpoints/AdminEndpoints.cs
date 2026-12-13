
using System.Security.Claims;
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EnergyAccounting.Api.Services;

namespace EnergyAccounting.Api.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        // Отримання сповіщень поточного пасажира.
        app.MapGet("/api/notifications", async (
            ClaimsPrincipal user,
            AppDbContext db) =>
        {
            string? userId = user.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Results.Unauthorized();

            var notifications = await db.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new
                {
                    n.Id,
                    n.Title,
                    n.Message,
                    n.TripId,
                    n.CreatedAt,
                    n.IsRead
                })
                .ToListAsync();

            return Results.Ok(notifications);
        })
        .RequireAuthorization();

        // Позначення сповіщення як прочитаного.
        app.MapPost("/api/notifications/{id:guid}/read", async (
            Guid id,
            ClaimsPrincipal user,
            AppDbContext db) =>
        {
            string? userId = user.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Results.Unauthorized();

            var notification = await db.Notifications
                .FirstOrDefaultAsync(n =>
                    n.Id == id && n.UserId == userId);

            if (notification == null)
            {
                return Results.NotFound(new
                {
                    message = "Сповіщення не знайдено."
                });
            }

            notification.IsRead = true;

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                message = "Сповіщення позначено як прочитане."
            });
        })
        .RequireAuthorization();

        var admin = app.MapGroup("/api/admin")
            .RequireAuthorization(policy =>
                policy.RequireRole("Admin"));

        // Перегляд активних перевізників.
        app.MapGet("/api/carriers", async (AppDbContext db) =>
            Results.Ok(
                await db.Carriers
                    .AsNoTracking()
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.Name)
                    .Select(c => new
                    {
                        c.Id,
                        c.Name,
                        c.Phone,
                        c.Email,
                        c.IsActive
                    })
                    .ToListAsync()));

        // Додавання перевізника.
        admin.MapPost("/carriers", async (
            CarrierRequest request,
            AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new
                {
                    message = "Вкажіть назву перевізника."
                });
            }

            var carrier = new Carrier
            {
                Name = request.Name.Trim(),
                Phone = request.Phone?.Trim(),
                Email = request.Email?.Trim()
            };

            db.Carriers.Add(carrier);
            await db.SaveChangesAsync();

            return Results.Created(
                $"/api/carriers/{carrier.Id}",
                carrier);
        });

        // Редагування перевізника.
        admin.MapPut("/carriers/{id:int}", async (
            int id,
            CarrierRequest request,
            AppDbContext db) =>
        {
            var carrier = await db.Carriers.FindAsync(id);

            if (carrier == null)
                return Results.NotFound();

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new
                {
                    message = "Вкажіть назву перевізника."
                });
            }

            carrier.Name = request.Name.Trim();
            carrier.Phone = request.Phone?.Trim();
            carrier.Email = request.Email?.Trim();
            carrier.IsActive = request.IsActive;

            await db.SaveChangesAsync();

            return Results.Ok(carrier);
        });

        // Скасування рейсу та повідомлення пасажирів.
        admin.MapPost("/trips/{tripId:int}/cancel", async (
            int tripId,
            AppDbContext db,
            UserManager<IdentityUser> userManager,
            EmailNotificationService emailService) =>
        {
            var trip = await db.Trips
                .FirstOrDefaultAsync(t => t.Id == tripId);

            if (trip == null)
            {
                return Results.NotFound(new
                {
                    message = "Рейс не знайдено."
                });
            }

            trip.IsCancelled = true;

            var ids = await db.Bookings
                .Where(b =>
                    b.TripId == tripId &&
                    b.Status == BookingState.Active &&
                    b.UserId != null)
                .Select(b => b.UserId!)
                .Distinct()
                .ToListAsync();

            foreach (var uid in ids)
            {
                string message =
                    $"Рейс {trip.FromCity} — {trip.ToCity} скасовано. " +
                    "Ваше бронювання більше не дійсне.";

                db.Notifications.Add(new PassengerNotification
                {
                    UserId = uid,
                    TripId = tripId,
                    Title = "Рейс скасовано",
                    Message = message,
                    CreatedAt = DateTime.UtcNow
                });

                var passenger =
                    await userManager.FindByIdAsync(uid);

                if (!string.IsNullOrWhiteSpace(passenger?.Email))
                {
                    try
                    {
                        await emailService.SendAsync(
                            passenger.Email,
                            "Рейс скасовано",
                            message);
                    }
                    catch
                    {
                        // Внутрішнє сповіщення збережеться,
                        // навіть якщо email тимчасово недоступний.
                    }
                }
            }

            var active = await db.Bookings
                .Where(b =>
                    b.TripId == tripId &&
                    b.Status == BookingState.Active)
                .ToListAsync();

            foreach (var booking in active)
            {
                booking.Status = BookingState.Cancelled;
                booking.CancelledAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                notified = ids.Count,
                message = "Рейс скасовано, пасажирів повідомлено."
            });
        });

        // Загальна статистика адміністратора.
        admin.MapGet("/dashboard", async (
            AppDbContext db,
            UserManager<IdentityUser> userManager) =>
        {
            var trips = await db.Trips
                .Include(t => t.Seats)
                .Include(t => t.Bookings)
                .ToListAsync();

            var bookings = await db.Bookings.ToListAsync();

            var passengers =
                await userManager.GetUsersInRoleAsync("Passenger");

            int activeBookings = bookings.Count(b =>
                b.Status == BookingState.Active);

            int cancelledBookings = bookings.Count(b =>
                b.Status == BookingState.Cancelled);

            int totalSeats = trips.Sum(t => t.Seats.Count);

            int occupiedSeats = trips.Sum(t =>
                t.Bookings.Count(b =>
                    b.Status == BookingState.Active));

            return Results.Ok(new
            {
                totalTrips = trips.Count,
                totalPassengers = passengers.Count,
                totalBookings = bookings.Count,
                activeBookings,
                cancelledBookings,
                totalSeats,
                occupiedSeats,
                availableSeats = Math.Max(
                    0,
                    totalSeats - occupiedSeats),
                occupancyPercent = totalSeats == 0
                    ? 0
                    : Math.Round(
                        occupiedSeats * 100.0 / totalSeats,
                        1)
            });
        });

        // Список пасажирів.
        admin.MapGet("/passengers", async (
            AppDbContext db,
            UserManager<IdentityUser> userManager) =>
        {
            var users =
                await userManager.GetUsersInRoleAsync("Passenger");

            var bookings = await db.Bookings
                .AsNoTracking()
                .ToListAsync();

            var result = users.Select(user =>
            {
                var userBookings = bookings
                    .Where(b => b.UserId == user.Id)
                    .ToList();

                return new
                {
                    id = user.Id,
                    email = user.Email,
                    totalBookings = userBookings.Count,
                    activeBookings = userBookings.Count(b =>
                        b.Status == BookingState.Active),
                    cancelledBookings = userBookings.Count(b =>
                        b.Status == BookingState.Cancelled)
                };
            });

            return Results.Ok(result);
        });


        // Скасування окремого бронювання адміністратором.
        admin.MapPost("/bookings/{id:guid}/cancel", async (
            Guid id,
            AppDbContext db) =>
        {
            var booking = await db.Bookings
                .Include(b => b.Seat)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return Results.NotFound(new
                {
                    message = "Бронювання не знайдено."
                });
            }

            if (booking.Status == BookingState.Cancelled)
            {
                return Results.Conflict(new
                {
                    message = "Бронювання вже скасовано."
                });
            }

            booking.Status = BookingState.Cancelled;
            booking.CancelledAt = DateTime.UtcNow;

            // Звільнення місця після скасування бронювання.
            if (booking.Seat != null)
            {
                booking.Seat.IsAvailable = true;
            }

            if (!string.IsNullOrWhiteSpace(booking.UserId))
            {
                db.Notifications.Add(new PassengerNotification
                {
                    UserId = booking.UserId,
                    TripId = booking.TripId,
                    Title = "Бронювання скасовано",
                    Message = "Адміністратор скасував ваше бронювання. " +
                        "Зверніться до перевізника за уточненнями.",
                    CreatedAt = DateTime.UtcNow
                });
            }

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                message = "Бронювання скасовано, пасажира повідомлено."
            });
        });

        // Перегляд усіх бронювань.
        admin.MapGet("/bookings", async (
            AppDbContext db,
            UserManager<IdentityUser> userManager) =>
        {
            var bookings = await db.Bookings
                .AsNoTracking()
                .Include(b => b.Trip)
                .Include(b => b.Seat)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            var users = await userManager.Users
                .ToDictionaryAsync(u => u.Id, u => u.Email);

            var result = bookings.Select(booking => new
            {
                booking.Id,
                booking.TripId,
                booking.SeatId,
                booking.UserId,

                passengerEmail =
                    booking.UserId != null &&
                    users.ContainsKey(booking.UserId)
                        ? users[booking.UserId]
                        : "Невідомий користувач",

                booking.CreatedAt,
                status = booking.Status.ToString(),
                booking.CancelledAt,

                trip = booking.Trip == null ? null : new
                {
                    booking.Trip.FromCity,
                    booking.Trip.ToCity,
                    booking.Trip.DepartureAt,
                    booking.Trip.ArrivalAt,
                    booking.Trip.Price
                },

                seat = booking.Seat == null ? null : new
                {
                    booking.Seat.SeatNumber
                }
            });

            return Results.Ok(result);
        });

        // Ручне повідомлення пасажирам рейсу.
        admin.MapPost("/trips/{tripId:int}/notify", async (
            int tripId,
            NotificationRequest request,
            AppDbContext db,
            UserManager<IdentityUser> userManager,
            EmailNotificationService emailService) =>
        {
            if (string.IsNullOrWhiteSpace(request.Title) ||
                string.IsNullOrWhiteSpace(request.Message))
            {
                return Results.BadRequest(new
                {
                    message = "Заповніть заголовок і текст повідомлення."
                });
            }

            var trip = await db.Trips
                .FirstOrDefaultAsync(t => t.Id == tripId);

            if (trip == null)
            {
                return Results.NotFound(new
                {
                    message = "Рейс не знайдено."
                });
            }

            var passengerIds = await db.Bookings
                .Where(b =>
                    b.TripId == tripId &&
                    b.Status == BookingState.Active &&
                    b.UserId != null)
                .Select(b => b.UserId!)
                .Distinct()
                .ToListAsync();

            if (passengerIds.Count == 0)
            {
                return Results.Ok(new
                {
                    sent = 0,
                    message = "На цей рейс немає активних бронювань."
                });
            }

            foreach (string userId in passengerIds)
            {
                db.Notifications.Add(new PassengerNotification
                {
                    UserId = userId,
                    TripId = tripId,
                    Title = request.Title.Trim(),
                    Message = request.Message.Trim(),
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false
                });

                var passenger =
                    await userManager.FindByIdAsync(userId);

                if (!string.IsNullOrWhiteSpace(passenger?.Email))
                {
                    try
                    {
                        await emailService.SendAsync(
                            passenger.Email,
                            request.Title.Trim(),
                            request.Message.Trim());
                    }
                    catch
                    {
                        // Збереження внутрішнього сповіщення не залежить
                        // від доступності SMTP.
                    }
                }
            }

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                sent = passengerIds.Count,
                message =
                    $"Сповіщення створено для {passengerIds.Count} пасажирів."
            });
        });
    }
}

public class NotificationRequest
{
    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}

public class CarrierRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public bool IsActive { get; set; } = true;
}
