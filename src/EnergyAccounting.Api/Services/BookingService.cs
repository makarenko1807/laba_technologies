using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Repositories;

namespace EnergyAccounting.Api.Services;

public class BookingService
{
    private readonly IBookingRepository _bookingRepository;

    public BookingService(IBookingRepository bookingRepository)
    {
        _bookingRepository = bookingRepository;
    }

    public async Task<BookingResult> CreateBookingAsync(
        int tripId,
        string? seatId)
    {
        if (tripId <= 0 || string.IsNullOrWhiteSpace(seatId))
        {
            return new BookingResult(
                BookingStatus.Invalid,
                null,
                "Некоректний ID рейсу або номер місця.");
        }

        seatId = seatId.Trim();

        // Перевіряємо, чи існує місце на цьому рейсі
        var seat = await _bookingRepository.FindSeatAsync(tripId, seatId);

        if (seat == null)
        {
            return new BookingResult(
                BookingStatus.Invalid,
                null,
                "Такого місця на вказаному рейсі не існує.");
        }

        // Перевіряємо доступність місця
        if (!seat.IsAvailable)
        {
            return new BookingResult(
                BookingStatus.Invalid,
                null,
                "Це місце недоступне для бронювання.");
        }

        // Перевіряємо, чи немає активного бронювання
        var existingBooking = await _bookingRepository.FindActiveAsync(
            tripId,
            seatId);

        if (existingBooking != null)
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
            CreatedAt = DateTime.UtcNow
        };

        await _bookingRepository.AddAsync(booking);

        return new BookingResult(
            BookingStatus.Created,
            booking,
            "Бронювання успішно створено.");
    }

    public async Task<List<Booking>> GetAllBookingsAsync()
    {
        return await _bookingRepository.GetAllAsync();
    }
}

public enum BookingStatus
{
    Created,
    Conflict,
    Invalid
}

public record BookingResult(
    BookingStatus Status,
    Booking? Booking,
    string Message);