namespace EnergyAccounting.Api.Contracts;

//доповнення лр7
public class TripDetailsResponse
{
    public int Id { get; set; }

    public string FromCity { get; set; } = string.Empty;

    public string ToCity { get; set; } = string.Empty;

    public DateTime DepartureAt { get; set; }

    public DateTime ArrivalAt { get; set; }

    public string Stops { get; set; } = string.Empty;

    public string Platform { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int TotalSeats { get; set; }

    public int AvailableSeats { get; set; }

    public List<TripSeatResponse> Seats { get; set; } = new();
}

public class TripSeatResponse
{
    public string SeatNumber { get; set; } = string.Empty;

    public bool IsAvailable { get; set; }
}