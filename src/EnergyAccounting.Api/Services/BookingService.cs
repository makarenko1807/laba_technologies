
using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Repositories;
using Microsoft.EntityFrameworkCore;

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
        string? seatId,
        string userId)
    {
        if (tripId <= 0 ||
            string.IsNullOrWhiteSpace(seatId) ||
            string.IsNullOrWhiteSpace(userId))
        {
            return new BookingResult(
                BookingStatus.Invalid,
                null,
                "Некоректні дані бронювання.");
        }

        seatId = seatId.Trim();

        var seat = await _bookingRepository.FindSeatAsync(
            tripId,
            seatId);

        if (seat == null || !seat.IsAvailable)
        {
            return new BookingResult(
                BookingStatus.Invalid,
                null,
                "Місце недоступне для бронювання.");
        }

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
            UserId = userId,
            Status = BookingState.Active,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            await _bookingRepository.AddAsync(booking);
        }
        catch (DbUpdateException)
        {
            return new BookingResult(
                BookingStatus.Conflict,
                null,
                "Це місце щойно забронював інший пасажир. Оберіть інше місце.");
        }

        return new BookingResult(
            BookingStatus.Created,
            booking,
            "Бронювання успішно створено.");
    }

    public async Task<BookingResult> CancelBookingAsync(
        Guid bookingId,
        string userId)
    {
        if (bookingId == Guid.Empty)
        {
            return new BookingResult(
                BookingStatus.Invalid,
                null,
                "Некоректний ідентифікатор бронювання.");
        }

        var booking = await _bookingRepository.FindByIdAsync(
            bookingId,
            userId);

        if (booking == null)
        {
            return new BookingResult(
                BookingStatus.NotFound,
                null,
                "Бронювання не знайдено.");
        }

        if (booking.Status == BookingState.Cancelled)
        {
            return new BookingResult(
                BookingStatus.Conflict,
                booking,
                "Бронювання вже скасовано.");
        }

        await _bookingRepository.CancelAsync(booking);

        return new BookingResult(
            BookingStatus.Cancelled,
            booking,
            "Бронювання успішно скасовано, місце звільнено.");
    }

    public async Task<List<Booking>> GetUserBookingsAsync(string userId)
    {
        return await _bookingRepository.GetByUserAsync(userId);
    }
}

public enum BookingStatus
{
    Created,
    Conflict,
    Invalid,
    Cancelled,
    NotFound
}

public record BookingResult(
    BookingStatus Status,
    Booking? Booking,
    string Message);
