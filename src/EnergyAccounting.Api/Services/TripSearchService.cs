
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Api.Services;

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
        DateOnly? date,
        string? tripType = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        string? sort = null)
    {
        IQueryable<Trip> query = _context.Trips
            .AsNoTracking()
            .Where(trip => !trip.IsCancelled)
            .Include(trip => trip.Carrier);

        if (date.HasValue)
        {
            DateTime selectedDate =
                date.Value.ToDateTime(TimeOnly.MinValue).Date;

            query = query.Where(trip =>
                trip.DepartureAt.Date == selectedDate);
        }

        if (!string.IsNullOrWhiteSpace(tripType))
        {
            query = query.Where(trip =>
                trip.TripType == tripType);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(trip =>
                trip.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(trip =>
                trip.Price <= maxPrice.Value);
        }

        query = sort?.ToLowerInvariant() switch
        {
            "price" => query.OrderBy(trip => trip.Price),
            "price-desc" => query.OrderByDescending(trip => trip.Price),
            "arrival" => query.OrderBy(trip => trip.ArrivalAt),
            _ => query.OrderBy(trip => trip.DepartureAt)
        };

        List<Trip> trips = await query.ToListAsync();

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

    public async Task<Trip?> GetDetailsAsync(int id)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _context.Trips
            .AsNoTracking()
            .Include(trip => trip.Carrier)
            .Include(trip => trip.Seats)
                .ThenInclude(seat => seat.Bookings)
            .FirstOrDefaultAsync(trip => trip.Id == id);
    }
}
