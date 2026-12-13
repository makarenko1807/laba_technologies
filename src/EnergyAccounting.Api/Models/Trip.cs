
namespace EnergyAccounting.Api.Models;

public class Trip
{
    public int Id { get; set; }

    public string FromCity { get; set; } = string.Empty;

    public string ToCity { get; set; } = string.Empty;

    public DateTime DepartureAt { get; set; }

    public DateTime ArrivalAt { get; set; }

    public string Stops { get; set; } = string.Empty;

    public string Platform { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string TripType { get; set; } = "Local";

    public int? CarrierId { get; set; }

    public Carrier? Carrier { get; set; }

    public bool IsCancelled { get; set; }

    public List<Seat> Seats { get; set; } = new();

    public List<Booking> Bookings { get; set; } = new();
}
