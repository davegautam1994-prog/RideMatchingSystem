using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RideMatchingSystem.Core.Entities;
using RideMatchingSystem.Core.Interfaces;
using RideMatchingSystem.Services.Matching;
using System.Collections.Concurrent;

namespace RideMatchingSystem.Services.Background
{
    public class RideSearchBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<RideSearchBackgroundService> _logger;
        private readonly ConcurrentDictionary<Guid, RideSearchContext> _activeRideSearches;

        public RideSearchBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<RideSearchBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _activeRideSearches = new ConcurrentDictionary<Guid, RideSearchContext>();
        }

        public void StartRideSearch(Guid rideId, double pickupLat, double pickupLon, int maxSearchSeconds = 30)
        {
            var cts = new CancellationTokenSource();
            var context = new RideSearchContext
            {
                RideId = rideId,
                PickupLatitude = pickupLat,
                PickupLongitude = pickupLon,
                CancellationTokenSource = cts,
                MaxSearchSeconds = maxSearchSeconds
            };

            _activeRideSearches.TryAdd(rideId, context);
            _logger.LogInformation($"Started ride search for ride {rideId}");
        }

        public void StopRideSearch(Guid rideId)
        {
            if (_activeRideSearches.TryRemove(rideId, out var context))
            {
                context.CancellationTokenSource.Cancel();
                _logger.LogInformation($"Stopped ride search for ride {rideId}");
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Ride Search Background Service is starting");

            while (!stoppingToken.IsCancellationRequested)
            {
                var searchesToProcess = _activeRideSearches.Values.ToList();

                foreach (var search in searchesToProcess)
                {
                    if (search.CancellationTokenSource.Token.IsCancellationRequested)
                        continue;

                    // Check if search has timed out
                    if (DateTime.UtcNow > search.StartedAt.AddSeconds(search.MaxSearchSeconds))
                    {
                        await HandleSearchTimeout(search);
                        continue;
                    }

                    // Attempt to find a driver
                    await AttemptDriverMatch(search);
                }

                await Task.Delay(2000, stoppingToken); // Check every 2 seconds
            }
        }

        private async Task AttemptDriverMatch(RideSearchContext search)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var matchingService = scope.ServiceProvider.GetRequiredService<IRideMatchingService>();
                var rideRepository = scope.ServiceProvider.GetRequiredService<IRideRepository>();

                var driver = await matchingService.FindNearestDriverAsync(
                    search.PickupLatitude,
                    search.PickupLongitude,
                    3.0); // Start with 3km radius

                if (driver != null)
                {
                    var assigned = await matchingService.AssignDriverToRideAsync(search.RideId, driver.Id);
                    if (assigned)
                    {
                        StopRideSearch(search.RideId);
                        _logger.LogInformation($"Successfully matched driver {driver.Id} to ride {search.RideId}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error matching driver for ride {search.RideId}");
            }
        }

        private async Task HandleSearchTimeout(RideSearchContext search)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var rideRepository = scope.ServiceProvider.GetRequiredService<IRideRepository>();

                var ride = await rideRepository.GetByIdAsync(search.RideId);
                if (ride != null && ride.Status == RideStatus.Searching)
                {
                    ride.Status = RideStatus.NoDriversFound;
                    await rideRepository.UpdateAsync(ride);
                }

                StopRideSearch(search.RideId);
                _logger.LogWarning($"Ride search timed out for ride {search.RideId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error handling timeout for ride {search.RideId}");
            }
        }

        private class RideSearchContext
        {
            public Guid RideId { get; set; }
            public double PickupLatitude { get; set; }
            public double PickupLongitude { get; set; }
            public CancellationTokenSource CancellationTokenSource { get; set; } = null!;
            public DateTime StartedAt { get; set; } = DateTime.UtcNow;
            public int MaxSearchSeconds { get; set; } = 30;
        }
    }
}
