
namespace EnergyAccounting.Api.Models;

public class Booking
{
    public Guid Id { get; set; }

    public int TripId { get; set; }

    public string SeatId { get; set; } = string.Empty;

    public string? UserId { get; set; }
    public DateTime CreatedAt { get; set; }

    // Статус бронювання: активне або скасоване
    public BookingState Status { get; set; } = BookingState.Active;

    // Дата скасування. Для активного бронювання залишається null
    public DateTime? CancelledAt { get; set; }

    // Зв'язок із рейсом
    public Trip? Trip { get; set; }

    // Зв'язок із конкретним місцем
    public Seat? Seat { get; set; }
}
