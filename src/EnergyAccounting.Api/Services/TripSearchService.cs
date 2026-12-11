using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Api.Services;

//доповнення лр7
public class TripSearchService
{
    private readonly AppDbContext _context;

    public TripSearchService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Trip>> SearchAsync(
        string? from,
        string? to,
        DateOnly? date)
    {
        IQueryable<Trip> query = _context.Trips
            .AsNoTracking();

        if (date.HasValue)
        {
            DateTime selectedDate =
                date.Value.ToDateTime(TimeOnly.MinValue).Date;

            query = query.Where(trip =>
                trip.DepartureAt.Date == selectedDate);
        }

        List<Trip> trips = await query
            .OrderBy(trip => trip.DepartureAt)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(from))
        {
            string departureCity = from.Trim();

            trips = trips
                .Where(trip => trip.FromCity.Contains(
                    departureCity,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(to))
        {
            string arrivalCity = to.Trim();

            trips = trips
                .Where(trip => trip.ToCity.Contains(
                    arrivalCity,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return trips;
    }

    //доповнення лр7: отримання рейсу з місцями та бронюваннями
    public async Task<Trip?> GetDetailsAsync(int id)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _context.Trips
            .AsNoTracking()
            .Include(trip => trip.Seats)
                .ThenInclude(seat => seat.Bookings)
            .FirstOrDefaultAsync(trip => trip.Id == id);
    }
}