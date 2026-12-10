
using EnergyAccounting.Api.Models;
using EnergyAccounting.Api.Rules;

namespace EnergyAccounting.Tests;

public class TripValidationRuleTests
{
    private static Trip CreateValidTrip()
    {
        return new Trip
        {
            FromCity = "Київ",
            ToCity = "Харків",
            DepartureAt = new DateTime(2026, 12, 15, 10, 0, 0),
            ArrivalAt = new DateTime(2026, 12, 15, 15, 0, 0),
            Price = 500
        };
    }

    [Fact]
    public void Validate_ValidTrip_ReturnsNull()
    {
        var trip = CreateValidTrip();

        var result = TripValidationRule.Validate(trip);

        Assert.Null(result);
    }

    [Theory]
    [InlineData("", "Харків")]
    [InlineData("Київ", "")]
    [InlineData("Київ", "Київ")]
    [InlineData("Київ", "київ")]
    public void Validate_InvalidCities_ReturnsError(
        string fromCity, string toCity)
    {
        var trip = CreateValidTrip();
        trip.FromCity = fromCity;
        trip.ToCity = toCity;

        var result = TripValidationRule.Validate(trip);

        Assert.NotNull(result);
    }

    [Fact]
    public void Validate_ArrivalBeforeDeparture_ReturnsError()
    {
        var trip = CreateValidTrip();
        trip.ArrivalAt = trip.DepartureAt;

        var result = TripValidationRule.Validate(trip);

        Assert.NotNull(result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Validate_InvalidPrice_ReturnsError(decimal price)
    {
        var trip = CreateValidTrip();
        trip.Price = price;

        var result = TripValidationRule.Validate(trip);

        Assert.NotNull(result);
    }
}
