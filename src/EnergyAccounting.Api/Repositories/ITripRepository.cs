
using EnergyAccounting.Api.Models;

namespace EnergyAccounting.Api.Repositories;

public interface ITripRepository
{
    Task AddAsync(Trip trip);

    Task<Trip?> GetByIdAsync(int id);

    Task SaveChangesAsync();

    void RemoveSeats(IEnumerable<Seat> seats);
}
