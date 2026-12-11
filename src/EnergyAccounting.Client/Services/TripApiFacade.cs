
using System.Net;
using System.Net.Http.Json;

namespace EnergyAccounting.Client;

//доповнення лр7
// Фасад об'єднує операції клієнта для роботи з автобусними рейсами.
public sealed class TripApiFacade
{
    private readonly HttpClient _httpClient;

    public TripApiFacade(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    // Отримання списку рейсів за містами та датою.
    public async Task<List<TripResponse>> SearchTripsAsync(
        string from,
        string to,
        DateOnly date)
    {
        string url =
            $"/api/trips?from={Uri.EscapeDataString(from.Trim())}" +
            $"&to={Uri.EscapeDataString(to.Trim())}" +
            $"&date={date:yyyy-MM-dd}";

        using HttpResponseMessage response =
            await _httpClient.GetAsync(url);

        response.EnsureSuccessStatusCode();

        List<TripResponse>? trips =
            await response.Content.ReadFromJsonAsync<List<TripResponse>>();

        return trips ?? new List<TripResponse>();
    }

    // Отримання детальної інформації про конкретний рейс.
    public async Task<TripResponse?> GetTripByIdAsync(int tripId)
    {
        if (tripId <= 0)
        {
            throw new ArgumentException(
                "ID рейсу має бути додатним числом.",
                nameof(tripId));
        }

        using HttpResponseMessage response =
            await _httpClient.GetAsync($"/api/trips/{tripId}");

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<TripResponse>();
    }
}
