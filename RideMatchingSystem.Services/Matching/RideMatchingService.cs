using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using RideMatchingSystem.Core.Entities;
using RideMatchingSystem.Core.Interfaces;
using System.Collections.Concurrent;

namespace RideMatchingSystem.Services.Matching
{
    public interface IRideMatchingService
    {
        Task<Driver?> FindNearestDriverAsync(double pickupLat, double pickupLon, double radiusInKm = 5.0);
        Task<bool> AssignDriverToRideAsync(Guid rideId, Guid driverId);
        Task CancelRideSearchAsync(Guid rideId);
    }

    public class RideMatchingService : IRideMatchingService
    {
        private readonly IDriverRepository _driverRepository;
        private readonly IRideRepository _rideRepository;
        private readonly ILogger<RideMatchingService> _logger;
        private readonly IMemoryCache _cache;
        private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _activeSearches;

        public RideMatchingService(
            IDriverRepository driverRepository,
            IRideRepository rideRepository,
            ILogger<RideMatchingService> logger,
            IMemoryCache cache)
        {
            _driverRepository = driverRepository;
            _rideRepository = rideRepository;
            _logger = logger;
            _cache = cache;
            _activeSearches = new ConcurrentDictionary<Guid, CancellationTokenSource>();
        }

        public async Task<Driver?> FindNearestDriverAsync(double pickupLat, double pickupLon, double radiusInKm = 5.0)
        {
            var drivers = await _driverRepository.GetAvailableDriversAsync(pickupLat, pickupLon, radiusInKm);
            return drivers.OrderBy(d => CalculateDistance(
                pickupLat, pickupLon,
                d.CurrentLatitude, d.CurrentLongitude))
                .FirstOrDefault();
        }

        public async Task<bool> AssignDriverToRideAsync(Guid rideId, Guid driverId)
        {
            try
            {
                var ride = await _rideRepository.GetByIdAsync(rideId);
                if (ride == null || ride.Status != RideStatus.Searching)
                    return false;

                var driver = await _driverRepository.GetByIdAsync(driverId);
                if (driver == null || !driver.IsOnline || !driver.IsAvailable)
                    return false;

                // Use optimistic concurrency - lock the driver
                driver.IsAvailable = false;
                await _driverRepository.UpdateAsync(driver);

                ride.DriverId = driverId;
                ride.Status = RideStatus.Accepted;
                ride.AcceptedAt = DateTime.UtcNow;
                await _rideRepository.UpdateAsync(ride);

                // Cancel any ongoing search
                CancelRideSearch(rideId);

                // Cache the active ride for quick lookups
                _cache.Set($"ride_active_{rideId}", ride, TimeSpan.FromMinutes(30));
                _cache.Set($"driver_active_{driverId}", rideId, TimeSpan.FromMinutes(30));

                _logger.LogInformation($"Driver {driverId} assigned to ride {rideId}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error assigning driver {driverId} to ride {rideId}");
                return false;
            }
        }

        public async Task CancelRideSearchAsync(Guid rideId)
        {
            CancelRideSearch(rideId);

            var ride = await _rideRepository.GetByIdAsync(rideId);
            if (ride != null && ride.Status == RideStatus.Searching)
            {
                ride.Status = RideStatus.Cancelled;
                ride.CancelledAt = DateTime.UtcNow;
                ride.CancellationReason = "User cancelled search";
                await _rideRepository.UpdateAsync(ride);
            }
        }

        private void CancelRideSearch(Guid rideId)
        {
            if (_activeSearches.TryRemove(rideId, out var cts))
            {
                cts.Cancel();
                cts.Dispose();
            }
        }

        private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
        {
            var R = 6371; // Earth's radius in km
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
