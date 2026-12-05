
namespace EnergyAccounting.Api.Models;

public class Seat
{
    public int Id { get; set; }

    public int TripId { get; set; }

    public string SeatNumber { get; set; } = string.Empty;

    public bool IsAvailable { get; set; }

    // Рейс, до якого належить місце
    public Trip? Trip { get; set; }

    // Історія бронювань цього місця
    public List<Booking> Bookings { get; set; } = new();
}
