using EnergyAccounting.Api.Models;

namespace EnergyAccounting.Api.Repositories;

public interface IBookingRepository
{
    Task<Seat?> FindSeatAsync(int tripId, string seatNumber);

    Task<Booking?> FindActiveAsync(int tripId, string seatId);

    Task AddAsync(Booking booking);

    Task<List<Booking>> GetAllAsync();
}