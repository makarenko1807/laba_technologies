
using EnergyAccounting.Api.Contracts;
using EnergyAccounting.Api.Data;
using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Repositories;
using EnergyAccounting.Api.Rules;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Api.Services;

public class TripManagementService : ITripManagementService
{
    private readonly AppDbContext _context;
    private readonly ITripRepository _repository;

    public TripManagementService(
        AppDbContext context,
        ITripRepository repository)
    {
        _context = context;
        _repository = repository;
    }

    public async Task<TripManagementResult> CreateAsync(
        UpsertTripRequest request)
    {
        if (request.CarrierId.HasValue &&
            !await _context.Carriers.AnyAsync(carrier =>
                carrier.Id == request.CarrierId.Value &&
                carrier.IsActive))
        {
            return Invalid(
                "Обраного перевізника не знайдено або він неактивний.");
        }

        var trip = CreateTripModel(request);

        string? validationError =
            TripValidationRule.Validate(trip);

        if (validationError != null)
        {
            return Invalid(validationError);
        }

        var seatNumbers = NormalizeSeats(request.SeatNumbers);

        if (seatNumbers.Error != null)
        {
            return Invalid(seatNumbers.Error);
        }

        if (seatNumbers.Values.Count == 0)
        {
            return Invalid("Потрібно додати хоча б одне місце.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            foreach (string number in seatNumbers.Values)
            {
                trip.Seats.Add(new Seat
                {
                    SeatNumber = number,
                    IsAvailable = true
                });
            }

            await _repository.AddAsync(trip);
            await _repository.SaveChangesAsync();

            await transaction.CommitAsync();

            return new TripManagementResult(
                TripManagementStatus.Created,
                trip,
                "Рейс успішно створено.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            return Failed(
                "Не вдалося зберегти рейс та його місця. Зміни скасовано.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<TripManagementResult> UpdateAsync(
        int id,
        UpsertTripRequest request)
    {
        if (id <= 0)
        {
            return Invalid("Некоректний ID рейсу.");
        }

        var trip = await _repository.GetByIdAsync(id);

        if (trip == null)
        {
            return new TripManagementResult(
                TripManagementStatus.NotFound,
                null,
                "Рейс із таким ID не знайдено.");
        }

        if (request.CarrierId.HasValue &&
            !await _context.Carriers.AnyAsync(carrier =>
                carrier.Id == request.CarrierId.Value &&
                carrier.IsActive))
        {
            return Invalid(
                "Обраного перевізника не знайдено або він неактивний.");
        }

        var updatedTrip = CreateTripModel(request);

        string? validationError =
            TripValidationRule.Validate(updatedTrip);

        if (validationError != null)
        {
            return Invalid(validationError);
        }

        var seatNumbers = NormalizeSeats(request.SeatNumbers);

        if (seatNumbers.Error != null)
        {
            return Invalid(seatNumbers.Error);
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            trip.FromCity = updatedTrip.FromCity;
            trip.ToCity = updatedTrip.ToCity;
            trip.DepartureAt = updatedTrip.DepartureAt;
            trip.ArrivalAt = updatedTrip.ArrivalAt;
            trip.Stops = updatedTrip.Stops;
            trip.Platform = updatedTrip.Platform;
            trip.Price = updatedTrip.Price;
            trip.TripType = updatedTrip.TripType;
            trip.CarrierId = updatedTrip.CarrierId;

            if (seatNumbers.Values.Count > 0)
            {
                var requested = new HashSet<string>(
                    seatNumbers.Values,
                    StringComparer.OrdinalIgnoreCase);

                var toRemove = trip.Seats
                    .Where(seat =>
                        !requested.Contains(seat.SeatNumber))
                    .ToList();

                if (toRemove.Any(seat =>
                    seat.Bookings.Count > 0))
                {
                    await transaction.RollbackAsync();

                    return Invalid(
                        "Неможливо видалити місця, для яких існують бронювання.");
                }

                _repository.RemoveSeats(toRemove);

                foreach (string number in seatNumbers.Values)
                {
                    bool exists = trip.Seats.Any(seat =>
                        string.Equals(
                            seat.SeatNumber,
                            number,
                            StringComparison.OrdinalIgnoreCase));

                    if (!exists)
                    {
                        trip.Seats.Add(new Seat
                        {
                            TripId = trip.Id,
                            SeatNumber = number,
                            IsAvailable = true
                        });
                    }
                }
            }

            await _repository.SaveChangesAsync();

            await transaction.CommitAsync();

            return new TripManagementResult(
                TripManagementStatus.Updated,
                trip,
                "Рейс успішно оновлено.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            return Failed(
                "Не вдалося зберегти зміни рейсу. Транзакцію скасовано.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static Trip CreateTripModel(
        UpsertTripRequest request)
    {
        return new Trip
        {
            FromCity = request.FromCity?.Trim() ?? "",
            ToCity = request.ToCity?.Trim() ?? "",
            DepartureAt = request.DepartureAt,
            ArrivalAt = request.ArrivalAt,
            Stops = request.Stops?.Trim() ?? "",
            Platform = request.Platform?.Trim() ?? "",
            Price = request.Price,

            TripType = string.Equals(
                request.TripType,
                "International",
                StringComparison.OrdinalIgnoreCase)
                    ? "International"
                    : "Local",

            CarrierId = request.CarrierId
        };
    }

    private static (
        List<string> Values,
        string? Error) NormalizeSeats(List<string>? seats)
    {
        var result = new List<string>();

        if (seats == null)
        {
            return (result, null);
        }

        foreach (string? seat in seats)
        {
            if (string.IsNullOrWhiteSpace(seat))
            {
                return (
                    result,
                    "Номер місця не може бути порожнім.");
            }

            string number = seat.Trim();

            if (number.Length > 10)
            {
                return (
                    result,
                    "Номер місця не може перевищувати 10 символів.");
            }

            if (result.Contains(
                number,
                StringComparer.OrdinalIgnoreCase))
            {
                return (
                    result,
                    $"Місце {number} вказане декілька разів.");
            }

            result.Add(number);
        }

        return (result, null);
    }

    private static TripManagementResult Invalid(string message)
    {
        return new TripManagementResult(
            TripManagementStatus.Invalid,
            null,
            message);
    }

    private static TripManagementResult Failed(string message)
    {
        return new TripManagementResult(
            TripManagementStatus.Failed,
            null,
            message);
    }
}

public enum TripManagementStatus
{
    Created,
    Updated,
    Invalid,
    NotFound,
    Failed
}

public record TripManagementResult(
    TripManagementStatus Status,
    Trip? Trip,
    string Message);
