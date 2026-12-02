using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;

namespace EnergyAccounting.Api.Services;

public class BookingService
{
    private readonly List<Booking> bookings = new();
    private readonly object bookingsLock = new();

    public BookingResult CreateBooking(int tripId, string? seatId)
    {
        if (tripId <= 0 || string.IsNullOrWhiteSpace(seatId))
        {
            return new BookingResult(
                BookingStatus.Invalid,
                null,
                "Некоректний ID рейсу або номер місця.");
        }

        seatId = seatId.Trim();

        lock (bookingsLock)
        {
            bool seatIsOccupied = bookings.Any(b =>
                b.TripId == tripId &&
                b.Status == "Active" &&
                b.SeatId.Equals(seatId, StringComparison.OrdinalIgnoreCase));

            if (seatIsOccupied)
            {
                return new BookingResult(
                    BookingStatus.Conflict,
                    null,
                    "Це місце вже заброньоване.");
            }

            var booking = new Booking
            {
                Id = Guid.NewGuid(),
                TripId = tripId,
                SeatId = seatId,
                Status = "Active",
                CreatedAt = DateTime.UtcNow
            };

            bookings.Add(booking);

            return new BookingResult(
                BookingStatus.Created,
                booking,
                "Бронювання успішно створено.");
        }
    }

    // Доповнення Учасника 3: скасування бронювання (UC-02)
    public BookingResult CancelBooking(Guid bookingId, AppDbContext? db = null)
    {
        if (bookingId == Guid.Empty)
        {
            return new BookingResult(
                BookingStatus.Invalid,
                null,
                "Некоректний ID бронювання.");
        }

        lock (bookingsLock)
        {
            var booking = bookings.FirstOrDefault(b => b.Id == bookingId);

            if (booking is null)
            {
                return new BookingResult(
                    BookingStatus.NotFound,
                    null,
                    "Бронювання з таким ID не знайдено.");
            }

            if (booking.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return new BookingResult(
                    BookingStatus.AlreadyCancelled,
                    booking,
                    "Бронювання вже скасовано.");
            }

            booking.Status = "Cancelled";

            // Звільняємо місце у базі даних InMemory, якщо воно там є
            if (db is not null)
            {
                var seat = db.Seats.FirstOrDefault(s =>
                    s.TripId == booking.TripId &&
                    s.SeatNumber.Equals(booking.SeatId, StringComparison.OrdinalIgnoreCase));

                if (seat is not null)
                {
                    seat.IsAvailable = true;
                    db.SaveChanges();
                }
            }

            return new BookingResult(
                BookingStatus.Cancelled,
                booking,
                "Бронювання успішно скасовано, місце звільнено.");
        }
    }

    public List<Booking> GetAllBookings()
    {
        lock (bookingsLock)
        {
            return bookings.ToList();
        }
    }
}

public enum BookingStatus
{
    Created,
    Conflict,
    Invalid,
    Cancelled,
    AlreadyCancelled,
    NotFound
}

public record BookingResult(
    BookingStatus Status,
    Booking? Booking,
    string Message);