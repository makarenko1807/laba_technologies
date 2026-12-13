
namespace EnergyAccounting.Api.Models;

public class Carrier
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public bool IsActive { get; set; } = true;

    public List<Trip> Trips { get; set; } = new();
}
