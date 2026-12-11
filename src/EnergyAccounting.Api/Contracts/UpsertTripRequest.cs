
namespace EnergyAccounting.Api.Contracts;

// Контракт для створення та редагування рейсу.
public class UpsertTripRequest
{
    public string FromCity { get; set; } = string.Empty;

    public string ToCity { get; set; } = string.Empty;

    public DateTime DepartureAt { get; set; }

    public DateTime ArrivalAt { get; set; }

    public string Stops { get; set; } = string.Empty;

    public string Platform { get; set; } = string.Empty;

    public decimal Price { get; set; }

    // Номери місць, які потрібно створити для рейсу.
    // Під час редагування порожній список означає
    // збереження поточного набору місць.
    public List<string> SeatNumbers { get; set; } = new();
}
