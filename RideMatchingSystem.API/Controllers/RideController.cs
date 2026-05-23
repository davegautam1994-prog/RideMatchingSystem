using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using RideMatchingSystem.Core.DTOs;
using RideMatchingSystem.Core.Entities;
using RideMatchingSystem.Core.Interfaces;
using RideMatchingSystem.Services.Background;
using RideMatchingSystem.Services.Matching;

namespace RideMatchingSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RideController : ControllerBase
    {
        private readonly IRideRepository _rideRepository;
        private readonly IRiderRepository _riderRepository;
        private readonly IRideMatchingService _matchingService;
        private readonly RideSearchBackgroundService _searchBackgroundService;
        private readonly IMemoryCache _cache;
        private readonly ILogger<RideController> _logger;

        public RideController(
            IRideRepository rideRepository,
            IRiderRepository riderRepository,
            IRideMatchingService matchingService,
            RideSearchBackgroundService searchBackgroundService,
            IMemoryCache cache,
            ILogger<RideController> logger)
        {
            _rideRepository = rideRepository;
            _riderRepository = riderRepository;
            _matchingService = matchingService;
            _searchBackgroundService = searchBackgroundService;
            _cache = cache;
            _logger = logger;
        }

        [HttpPost("request")]
        public async Task<IActionResult> RequestRide([FromBody] RideRequestDto requestDto)
        {
            // Check if rider already has an active ride
            var activeRide = await _rideRepository.GetActiveRideForRiderAsync(requestDto.RiderId);
            if (activeRide != null)
            {
                return BadRequest(new { message = "Rider already has an active ride" });
            }

            // Calculate estimated fare
            var distance = CalculateDistance(
                requestDto.PickupLatitude, requestDto.PickupLongitude,
                requestDto.DropoffLatitude, requestDto.DropoffLongitude);
            var estimatedFare = CalculateFare(distance);

            var ride = new Ride
            {
                Id = Guid.NewGuid(),
                RiderId = requestDto.RiderId,
                PickupLatitude = requestDto.PickupLatitude,
                PickupLongitude = requestDto.PickupLongitude,
                DropoffLatitude = requestDto.DropoffLatitude,
                DropoffLongitude = requestDto.DropoffLongitude,
                PickupAddress = requestDto.PickupAddress,
                DropoffAddress = requestDto.DropoffAddress,
                Status = RideStatus.Searching,
                EstimatedFare = estimatedFare,
                DistanceInKm = distance,
                RequestedAt = DateTime.UtcNow
            };

            var created = await _rideRepository.AddAsync(ride);

            // Start background search for driver
            _searchBackgroundService.StartRideSearch(created.Id, requestDto.PickupLatitude, requestDto.PickupLongitude);

            _logger.LogInformation($"Ride requested: {created.Id} for rider {requestDto.RiderId}");

            return Ok(new RideResponseDto
            {
                RideId = created.Id,
                Status = "Searching",
                EstimatedFare = estimatedFare,
                EstimatedArrival = DateTime.UtcNow.AddMinutes(5)
            });
        }

        [HttpGet("{rideId}/status")]
        public async Task<IActionResult> GetRideStatus(Guid rideId)
        {
            var cacheKey = $"ride_status_{rideId}";

            if (!_cache.TryGetValue(cacheKey, out RideStatusResponseDto? status))
            {
                var ride = await _rideRepository.GetByIdAsync(rideId);
                if (ride == null)
                    return NotFound();

                status = new RideStatusResponseDto
                {
                    RideId = ride.Id,
                    Status = ride.Status.ToString(),
                    Fare = ride.Status == RideStatus.Completed ? ride.FinalFare : ride.EstimatedFare
                };

                if (ride.DriverId.HasValue)
                {
                    var driverRepo = HttpContext.RequestServices.GetRequiredService<IDriverRepository>();
                    var driver = await driverRepo.GetByIdAsync(ride.DriverId.Value);
                    if (driver != null)
                    {
                        status.Driver = new DriverResponseDto
                        {
                            Id = driver.Id,
                            Name = driver.Name,
                            VehicleNumber = driver.VehicleNumber,
                            VehicleModel = driver.VehicleModel,
                            Rating = driver.Rating
                        };

                        status.DriverDistanceKm = CalculateDistance(
                            ride.PickupLatitude, ride.PickupLongitude,
                            driver.CurrentLatitude, driver.CurrentLongitude);
                    }
                }

                _cache.Set(cacheKey, status, TimeSpan.FromSeconds(30));
            }

            return Ok(status);
        }

        [HttpPost("{rideId}/cancel")]
        public async Task<IActionResult> CancelRide(Guid rideId, [FromBody] string? reason = null)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);
            if (ride == null)
                return NotFound();

            if (ride.Status != RideStatus.Searching && ride.Status != RideStatus.Accepted)
            {
                return BadRequest(new { message = $"Cannot cancel ride in {ride.Status} status" });
            }

            ride.Status = RideStatus.Cancelled;
            ride.CancelledAt = DateTime.UtcNow;
            ride.CancellationReason = reason ?? "User cancelled";
            await _rideRepository.UpdateAsync(ride);

            // Stop background search if still searching
            if (ride.Status == RideStatus.Searching)
            {
                await _matchingService.CancelRideSearchAsync(rideId);
            }

            // Free up the driver if one was assigned
            if (ride.DriverId.HasValue)
            {
                var driverRepo = HttpContext.RequestServices.GetRequiredService<IDriverRepository>();
                var driver = await driverRepo.GetByIdAsync(ride.DriverId.Value);
                if (driver != null)
                {
                    driver.IsAvailable = true;
                    await driverRepo.UpdateAsync(driver);
                }
            }

            _logger.LogInformation($"Ride {rideId} cancelled by user");

            return Ok(new { message = "Ride cancelled successfully" });
        }

        [HttpPost("{rideId}/complete")]
        public async Task<IActionResult> CompleteRide(Guid rideId, [FromBody] decimal? finalFare = null)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);
            if (ride == null)
                return NotFound();

            if (ride.Status != RideStatus.InProgress)
            {
                return BadRequest(new { message = $"Cannot complete ride in {ride.Status} status" });
            }

            ride.Status = RideStatus.Completed;
            ride.CompletedAt = DateTime.UtcNow;
            ride.FinalFare = finalFare ?? ride.EstimatedFare;
            await _rideRepository.UpdateAsync(ride);

            // Free up the driver
            if (ride.DriverId.HasValue)
            {
                var driverRepo = HttpContext.RequestServices.GetRequiredService<IDriverRepository>();
                var driver = await driverRepo.GetByIdAsync(ride.DriverId.Value);
                if (driver != null)
                {
                    driver.IsAvailable = true;
                    driver.TotalRides++;
                    await driverRepo.UpdateAsync(driver);
                }
            }

            // Clear cache
            _cache.Remove($"ride_status_{rideId}");

            return Ok(new { message = "Ride completed successfully", fare = ride.FinalFare });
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

        private decimal CalculateFare(double distanceInKm)
        {
            decimal baseFare = 50; // ₹50 base fare
            decimal perKmRate = 12; // ₹12 per km
            decimal perMinuteRate = 2; // ₹2 per minute

            var estimatedTimeMinutes = distanceInKm * 2; // Assume 2 minutes per km
            var fare = baseFare + (decimal)distanceInKm * perKmRate + (decimal)estimatedTimeMinutes * perMinuteRate;

            return Math.Round(fare, 2);
        }
    }
}
