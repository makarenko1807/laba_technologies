using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Api.Repositories;

public class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _context;

    public BookingRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Seat?> FindSeatAsync(int tripId, string seatNumber)
    {
        return await _context.Seats
            .FirstOrDefaultAsync(s =>
                s.TripId == tripId &&
                s.SeatNumber == seatNumber);
    }

    public async Task<Booking?> FindActiveAsync(int tripId, string seatId)
    {
        return await _context.Bookings
            .FirstOrDefaultAsync(b =>
                b.TripId == tripId &&
                b.SeatId == seatId &&
                b.Status == BookingState.Active);
    }

    public async Task AddAsync(Booking booking)
    {
        await _context.Bookings.AddAsync(booking);
        await _context.SaveChangesAsync();
    }

    public async Task<List<Booking>> GetAllAsync()
    {
        return await _context.Bookings
            .AsNoTracking()
            .ToListAsync();
    }
    public async Task<Booking?> FindByIdAsync(Guid id)
    {
        return await _context.Bookings.FirstOrDefaultAsync(b => b.Id == id);
    }

    public async Task CancelAsync(Booking booking)
    {
        booking.Status = BookingState.Cancelled;
        booking.CancelledAt = DateTime.UtcNow;

        var seat = await _context.Seats.FirstOrDefaultAsync(s =>
            s.TripId == booking.TripId &&
            s.SeatNumber == booking.SeatId);

        if (seat != null)
        {
            seat.IsAvailable = true;
        }

        await _context.SaveChangesAsync();
    }
}