using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using RideMatchingSystem.Core.DTOs;
using RideMatchingSystem.Core.Entities;
using RideMatchingSystem.Core.Interfaces;

namespace RideMatchingSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DriverController : ControllerBase
    {
        private readonly IDriverRepository _driverRepository;
        private readonly IMemoryCache _cache;
        private readonly ILogger<DriverController> _logger;

        public DriverController(
        IDriverRepository driverRepository,
        IMemoryCache cache,
        ILogger<DriverController> logger)
        {
            _driverRepository = driverRepository;
            _cache = cache;
            _logger = logger;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] DriverRegisterDto registerDto)
        {
            var driver = new Driver
            {
                Id = Guid.NewGuid(),
                Name = registerDto.Name,
                Email = registerDto.Email,
                PhoneNumber = registerDto.PhoneNumber,
                VehicleNumber = registerDto.VehicleNumber,
                VehicleModel = registerDto.VehicleModel,
                IsOnline = false,
                IsAvailable = false,
                CreatedAt = DateTime.UtcNow
            };

            var created = await _driverRepository.AddAsync(driver);
            return Ok(new { driverId = created.Id, message = "Driver registered successfully" });
        }

        [HttpPost("online")]
        public async Task<IActionResult> SetOnlineStatus([FromBody] DriverOnlineStatusDto statusDto)
        {
            await _driverRepository.UpdateDriverStatusAsync(statusDto.DriverId, statusDto.IsOnline);

            // Invalidate cache
            _cache.Remove($"driver_{statusDto.DriverId}");

            _logger.LogInformation($"Driver {statusDto.DriverId} status changed to {(statusDto.IsOnline ? "Online" : "Offline")}");
            return Ok(new { message = $"Driver is now {(statusDto.IsOnline ? "online" : "offline")}" });
        }

        [HttpPost("location")]
        public async Task<IActionResult> UpdateLocation([FromBody] DriverLocationUpdateDto locationDto)
        {
            await _driverRepository.UpdateDriverLocationAsync(
                locationDto.DriverId,
                locationDto.Latitude,
                locationDto.Longitude);

            // Update cache for quick access
            var cacheKey = $"driver_location_{locationDto.DriverId}";
            _cache.Set(cacheKey, new { locationDto.Latitude, locationDto.Longitude, TimeStamp = DateTime.UtcNow },
                TimeSpan.FromMinutes(5));

            _logger.LogDebug($"Driver {locationDto.DriverId} location updated to ({locationDto.Latitude}, {locationDto.Longitude})");
            return Ok(new { message = "Location updated successfully" });
        }

        [HttpGet("{driverId}")]
        public async Task<IActionResult> GetDriver(Guid driverId)
        {
            var cacheKey = $"driver_{driverId}";
            if (!_cache.TryGetValue(cacheKey, out DriverResponseDto? driver))
            {
                var driverEntity = await _driverRepository.GetByIdAsync(driverId);
                if (driverEntity == null)
                    return NotFound();

                driver = new DriverResponseDto
                {
                    Id = driverEntity.Id,
                    Name = driverEntity.Name,
                    VehicleNumber = driverEntity.VehicleNumber,
                    VehicleModel = driverEntity.VehicleModel,
                    IsOnline = driverEntity.IsOnline,
                    IsAvailable = driverEntity.IsAvailable,
                    CurrentLatitude = driverEntity.CurrentLatitude,
                    CurrentLongitude = driverEntity.CurrentLongitude,
                    Rating = driverEntity.Rating
                };

                _cache.Set(cacheKey, driver, TimeSpan.FromMinutes(5));
            }

            return Ok(driver);
        }

        [HttpGet("available/nearby")]
        public async Task<IActionResult> GetNearbyDrivers([FromQuery] double latitude, [FromQuery] double longitude, [FromQuery] double radius = 5.0)
        {
            var drivers = await _driverRepository.GetAvailableDriversAsync(latitude, longitude, radius);
            var response = drivers.Select(d => new DriverResponseDto
            {
                Id = d.Id,
                Name = d.Name,
                VehicleNumber = d.VehicleNumber,
                VehicleModel = d.VehicleModel,
                IsOnline = d.IsOnline,
                IsAvailable = d.IsAvailable,
                CurrentLatitude = d.CurrentLatitude,
                CurrentLongitude = d.CurrentLongitude,
                Rating = d.Rating
            });

            return Ok(response);
        }
    }

}
