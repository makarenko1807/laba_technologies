
namespace EnergyAccounting.Api.Contracts;

//доповнення лр4
public class TripResponse
{
    public int Id { get; set; }

    public string FromCity { get; set; } = string.Empty;

    public string ToCity { get; set; } = string.Empty;

    public DateTime DepartureAt { get; set; }

    public DateTime ArrivalAt { get; set; }

    public string Stops { get; set; } = string.Empty;

    public string Platform { get; set; } = string.Empty;

    public decimal Price { get; set; }
}
