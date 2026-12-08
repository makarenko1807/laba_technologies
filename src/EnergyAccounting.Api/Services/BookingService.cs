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

        var seat = await _bookingRepository.FindSeatAsync(tripId, seatId);

        if (seat == null)
        {
            return new BookingResult(
                BookingStatus.Invalid,
                null,
                "Вказане місце не знайдено на цьому рейсі.");
        }

        if (!seat.IsAvailable)
        {
            return new BookingResult(
                BookingStatus.Invalid,
                null,
                "Це місце недоступне для бронювання.");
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
            Status = BookingState.Active,
            CreatedAt = DateTime.UtcNow
        };

        await _bookingRepository.AddAsync(booking);

        return new BookingResult(
            BookingStatus.Created,
            booking,
            "Бронювання успішно створено.");
    }

    public async Task<BookingResult> CancelBookingAsync(Guid bookingId)
    {
        if (bookingId == Guid.Empty)
        {
            return new BookingResult(
                BookingStatus.Invalid,
                null,
                "Некоректний ідентифікатор бронювання.");
        }

        var booking = await _bookingRepository.FindByIdAsync(bookingId);

        if (booking == null)
        {
            return new BookingResult(
                BookingStatus.NotFound,
                null,
                "Бронювання з таким ID не знайдено.");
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

    public async Task<List<Booking>> GetAllBookingsAsync()
    {
        return await _bookingRepository.GetAllAsync();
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