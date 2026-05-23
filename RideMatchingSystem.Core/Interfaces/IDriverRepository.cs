using RideMatchingSystem.Core.Entities;

namespace RideMatchingSystem.Core.Interfaces
{
    public interface IDriverRepository : IRepository<Driver>
    {
        Task<IEnumerable<Driver>> GetAvailableDriversAsync(double latitude, double longitude, double radiusInKm = 5.0);
        Task UpdateDriverLocationAsync(Guid driverId, double latitude, double longitude);
        Task UpdateDriverStatusAsync(Guid driverId, bool isOnline);
        Task<Driver?> GetNearestDriverAsync(double latitude, double longitude, double radiusInKm = 5.0);
    }
}
