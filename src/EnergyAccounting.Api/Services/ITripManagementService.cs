
using EnergyAccounting.Api.Contracts;

namespace EnergyAccounting.Api.Services;

public interface ITripManagementService
{
    Task<TripManagementResult> CreateAsync(
        UpsertTripRequest request);

    Task<TripManagementResult> UpdateAsync(
        int id,
        UpsertTripRequest request);
}
