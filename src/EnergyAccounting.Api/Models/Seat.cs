
namespace EnergyAccounting.Api.Models;

//доповнення лр4
public class Seat
{
    public int Id { get; set; }

    public int TripId { get; set; }

    public string SeatNumber { get; set; } = string.Empty;

    public bool IsAvailable { get; set; }

    public Trip? Trip { get; set; }
}
