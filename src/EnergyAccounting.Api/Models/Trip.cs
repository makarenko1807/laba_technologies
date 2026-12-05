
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

    // Місця, доступні на цьому рейсі
    public List<Seat> Seats { get; set; } = new();

    // Бронювання, створені для цього рейсу
    public List<Booking> Bookings { get; set; } = new();
}
