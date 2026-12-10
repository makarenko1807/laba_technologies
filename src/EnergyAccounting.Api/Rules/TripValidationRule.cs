
using EnergyAccounting.Api.Models;

namespace EnergyAccounting.Api.Rules;

public static class TripValidationRule
{
    public static string? Validate(Trip trip)
    {
        if (trip == null)
            return "Рейс не може бути порожнім.";

        if (string.IsNullOrWhiteSpace(trip.FromCity))
            return "Місто відправлення обов'язкове.";

        if (string.IsNullOrWhiteSpace(trip.ToCity))
            return "Місто призначення обов'язкове.";

        if (string.Equals(
            trip.FromCity.Trim(),
            trip.ToCity.Trim(),
            StringComparison.OrdinalIgnoreCase))
            return "Місто відправлення та призначення мають відрізнятися.";

        if (trip.DepartureAt >= trip.ArrivalAt)
            return "Час прибуття має бути пізніше часу відправлення.";

        if (trip.Price <= 0)
            return "Вартість рейсу має бути більшою за нуль.";

        return null;
    }
}
