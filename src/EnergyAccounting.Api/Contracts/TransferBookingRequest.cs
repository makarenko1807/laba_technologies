
namespace EnergyAccounting.Api.Contracts;

public class TransferBookingRequest
{
    public int FirstTripId { get; set; }

    public string FirstSeatId { get; set; } = string.Empty;

    public int SecondTripId { get; set; }

    public string SecondSeatId { get; set; } = string.Empty;
}
