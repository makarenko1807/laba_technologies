

using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Api.Services;

//доповнення лр4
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

        //доповнення лр4: фільтрація за датою
        if (date.HasValue)
        {
            DateTime selectedDate =
                date.Value.ToDateTime(TimeOnly.MinValue).Date;

            query = query.Where(trip =>
                trip.DepartureAt.Date == selectedDate);
        }

        // Отримуємо рейси з бази даних
        List<Trip> trips = await query
            .OrderBy(trip => trip.DepartureAt)
            .ToListAsync();

        //доповнення лр4: пошук за містом відправлення
        if (!string.IsNullOrWhiteSpace(from))
        {
            string departureCity = from.Trim();

            trips = trips
                .Where(trip => trip.FromCity.Contains(
                    departureCity,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        //доповнення лр4: пошук за містом прибуття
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
}
