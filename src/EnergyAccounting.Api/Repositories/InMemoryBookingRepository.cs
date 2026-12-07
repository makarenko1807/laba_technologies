using EnergyAccounting.Api.Models;

namespace EnergyAccounting.Api.Repositories;

public class InMemoryBookingRepository : IBookingRepository
{
    private readonly List<Booking> _bookings = new();
    private readonly List<Seat> _seats;
    private readonly object _lock = new();

    public InMemoryBookingRepository(IEnumerable<Seat>? seats = null)
    {
        _seats = seats?.ToList() ?? new List<Seat>();
    }

    public Task<Seat?> FindSeatAsync(int tripId, string seatNumber)
    {
        lock (_lock)
        {
            var seat = _seats.FirstOrDefault(s =>
                s.TripId == tripId &&
                s.SeatNumber.Equals(
                    seatNumber,
                    StringComparison.OrdinalIgnoreCase));

            return Task.FromResult(seat);
        }
    }

    public Task<Booking?> FindActiveAsync(int tripId, string seatId)
    {
        lock (_lock)
        {
            var booking = _bookings.FirstOrDefault(b =>
                b.TripId == tripId &&
                b.SeatId.Equals(
                    seatId,
                    StringComparison.OrdinalIgnoreCase) &&
                b.Status == BookingState.Active);

            return Task.FromResult(booking);
        }
    }

    public Task AddAsync(Booking booking)
    {
        lock (_lock)
        {
            _bookings.Add(booking);
        }

        return Task.CompletedTask;
    }

    public Task<List<Booking>> GetAllAsync()
    {
        lock (_lock)
        {
            return Task.FromResult(_bookings.ToList());
        }
    }
}