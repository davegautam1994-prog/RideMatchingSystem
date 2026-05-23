using RideMatchingSystem.Core.Entities;
using RideMatchingSystem.Core.Interfaces;
using RideMatchingSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace RideMatchingSystem.Infrastructure.Repositories
{
    public class DriverRepository : Repository<Driver>, IDriverRepository
    {
        private readonly ApplicationDbContext _context;

        public DriverRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Driver>> GetAvailableDriversAsync(double latitude, double longitude, double radiusInKm = 5.0)
        {
            // Using a simplified approach - in production, use PostGIS or SQL Server spatial types
            var drivers = await _context.Drivers
                .Where(d => d.IsOnline && d.IsAvailable)
                .ToListAsync();

            // Filter by distance in memory (for simplicity)
            return drivers.Where(d => CalculateDistance(
                latitude, longitude,
                d.CurrentLatitude, d.CurrentLongitude) <= radiusInKm);
        }

        public async Task<Driver?> GetNearestDriverAsync(double latitude, double longitude, double radiusInKm = 5.0)
        {
            var drivers = await GetAvailableDriversAsync(latitude, longitude, radiusInKm);
            return drivers.OrderBy(d => CalculateDistance(
                latitude, longitude,
                d.CurrentLatitude, d.CurrentLongitude))
                .FirstOrDefault();
        }

        public async Task UpdateDriverLocationAsync(Guid driverId, double latitude, double longitude)
        {
            var driver = await GetByIdAsync(driverId);
            if (driver != null)
            {
                driver.CurrentLatitude = latitude;
                driver.CurrentLongitude = longitude;
                driver.LastLocationUpdate = DateTime.UtcNow;
                await UpdateAsync(driver);
            }
        }

        public async Task UpdateDriverStatusAsync(Guid driverId, bool isOnline)
        {
            var driver = await GetByIdAsync(driverId);
            if (driver != null)
            {
                driver.IsOnline = isOnline;
                driver.IsAvailable = isOnline; // When coming online, make available
                await UpdateAsync(driver);
            }
        }

        private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
        {
            var R = 6371;
            var dLat = ToRadians(lat2 - lat1);
            var dLon = ToRadians(lon2 - lon1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }

        private double ToRadians(double degrees) => degrees * Math.PI / 180;
    }
}
