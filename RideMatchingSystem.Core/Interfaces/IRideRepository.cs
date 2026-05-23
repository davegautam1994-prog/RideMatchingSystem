using RideMatchingSystem.Core.Entities;

namespace RideMatchingSystem.Core.Interfaces
{
    public interface IRideRepository : IRepository<Ride>
    {
        Task<IEnumerable<Ride>> GetRidesByRiderAsync(Guid riderId);
        Task<IEnumerable<Ride>> GetRidesByDriverAsync(Guid driverId);
        Task<Ride?> GetActiveRideForDriverAsync(Guid driverId);
        Task<Ride?> GetActiveRideForRiderAsync(Guid riderId);
        Task UpdateRideStatusAsync(Guid rideId, RideStatus status);
    }
}
