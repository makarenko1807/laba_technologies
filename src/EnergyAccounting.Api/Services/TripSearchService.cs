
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

        //доповнення лр4: фільтрація за містом відправлення
        if (!string.IsNullOrWhiteSpace(from))
        {
            string departureCity = from.Trim().ToLower();

            query = query.Where(trip =>
                trip.FromCity.ToLower().Contains(departureCity));
        }

        //доповнення лр4: фільтрація за містом прибуття
        if (!string.IsNullOrWhiteSpace(to))
        {
            string arrivalCity = to.Trim().ToLower();

            query = query.Where(trip =>
                trip.ToCity.ToLower().Contains(arrivalCity));
        }

        //доповнення лр4: фільтрація за датою
        if (date.HasValue)
        {
            DateTime selectedDate =
                date.Value.ToDateTime(TimeOnly.MinValue).Date;

            query = query.Where(trip =>
                trip.DepartureAt.Date == selectedDate);
        }

        return await query
            .OrderBy(trip => trip.DepartureAt)
            .ToListAsync();
    }
}
