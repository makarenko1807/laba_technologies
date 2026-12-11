
using System.Net;
using System.Text;
using System.Text.Json;
using EnergyAccounting.Client;

namespace EnergyAccounting.Tests;

//доповнення лр8
public class TripApiFacadeTests
{
    [Fact]
    public async Task SearchTripsAsync_ValidRequest_ReturnsTrips()
    {
        const string json = """
        [
            {
                "id": 1,
                "fromCity": "Київ",
                "toCity": "Львів",
                "departureAt": "2026-12-12T08:00:00",
                "arrivalAt": "2026-12-12T14:00:00",
                "stops": "Житомир, Рівне",
                "platform": "Платформа 1",
                "price": 650
            }
        ]
        """;

        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json")
            });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:5100")
        };

        var facade = new TripApiFacade(httpClient);

        var result = await facade.SearchTripsAsync(
            "Київ",
            "Львів",
            new DateOnly(2026, 12, 12));

        Assert.Single(result);
        Assert.Equal("Київ", result[0].FromCity);
        Assert.Equal("Львів", result[0].ToCity);
        Assert.Equal(HttpMethod.Get, handler.RequestMethod);

        Assert.Contains("/api/trips?", handler.RequestUri!.PathAndQuery);
        Assert.Contains("from=%D0%9A%D0%B8%D1%97%D0%B2",
            handler.RequestUri.PathAndQuery);
    }

    [Fact]
    public async Task SearchTripsAsync_EmptyResponse_ReturnsEmptyList()
    {
        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    "[]",
                    Encoding.UTF8,
                    "application/json")
            });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:5100")
        };

        var facade = new TripApiFacade(httpClient);

        var result = await facade.SearchTripsAsync(
            "Київ",
            "Львів",
            new DateOnly(2026, 12, 12));

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetTripByIdAsync_ExistingTrip_ReturnsTrip()
    {
        const string json = """
        {
            "id": 5,
            "fromCity": "Київ",
            "toCity": "Львів",
            "departureAt": "2026-12-12T08:00:00",
            "arrivalAt": "2026-12-12T14:00:00",
            "stops": "Житомир",
            "platform": "Платформа 2",
            "price": 700
        }
        """;

        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json")
            });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:5100")
        };

        var facade = new TripApiFacade(httpClient);

        var result = await facade.GetTripByIdAsync(5);

        Assert.NotNull(result);
        Assert.Equal(5, result.Id);
        Assert.Equal("Київ", result.FromCity);
        Assert.Equal("Львів", result.ToCity);

        Assert.Equal(HttpMethod.Get, handler.RequestMethod);
        Assert.Equal("/api/trips/5", handler.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task GetTripByIdAsync_UnknownId_ReturnsNull()
    {
        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.NotFound));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:5100")
        };

        var facade = new TripApiFacade(httpClient);

        var result = await facade.GetTripByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetTripByIdAsync_InvalidId_ThrowsException()
    {
        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:5100")
        };

        var facade = new TripApiFacade(httpClient);

        await Assert.ThrowsAsync<ArgumentException>(
            () => facade.GetTripByIdAsync(0));
    }

    // Перевірка, що фасад не втрачає детальну інформацію про місця.
    [Fact]
    public async Task GetTripByIdAsync_DetailedTrip_PreservesSeatInformation()
    {
        const string json = """
        {
            "id": 5,
            "fromCity": "Київ",
            "toCity": "Львів",
            "departureAt": "2026-12-12T08:00:00",
            "arrivalAt": "2026-12-12T14:00:00",
            "stops": "Житомир",
            "platform": "Платформа 2",
            "price": 700,
            "totalSeats": 3,
            "availableSeats": 2,
            "seats": [
                {
                    "seatNumber": "1",
                    "isAvailable": true
                },
                {
                    "seatNumber": "2",
                    "isAvailable": true
                },
                {
                    "seatNumber": "3",
                    "isAvailable": false
                }
            ]
        }
        """;

        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json")
            });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:5100")
        };

        var facade = new TripApiFacade(httpClient);

        var result = await facade.GetTripByIdAsync(5);

        Assert.NotNull(result);

        // Перевіряємо фактичні дані, які повертає клієнтський фасад.
        string serializedResult = JsonSerializer.Serialize(result);

        using JsonDocument document =
            JsonDocument.Parse(serializedResult);

        JsonElement root = document.RootElement;

        Assert.Equal(3, root.GetProperty("TotalSeats").GetInt32());
        Assert.Equal(2, root.GetProperty("AvailableSeats").GetInt32());

        JsonElement seats = root.GetProperty("Seats");

        Assert.Equal(3, seats.GetArrayLength());
        Assert.True(seats[0].GetProperty("IsAvailable").GetBoolean());
        Assert.False(seats[2].GetProperty("IsAvailable").GetBoolean());
    }
}
