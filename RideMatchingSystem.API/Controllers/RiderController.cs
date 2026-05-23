using Microsoft.AspNetCore.Mvc;
using RideMatchingSystem.Core.DTOs;
using RideMatchingSystem.Core.Entities;
using RideMatchingSystem.Core.Interfaces;

namespace RideMatchingSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RiderController : ControllerBase
    {
        private readonly IRiderRepository _riderRepository;
        private readonly ILogger<RiderController> _logger;

        public RiderController(IRiderRepository riderRepository, ILogger<RiderController> logger)
        {
            _riderRepository = riderRepository;
            _logger = logger;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RiderRegisterDto registerDto)
        {
            var rider = new Rider
            {
                Id = Guid.NewGuid(),
                Name = registerDto.Name,
                Email = registerDto.Email,
                PhoneNumber = registerDto.PhoneNumber,
                CreatedAt = DateTime.UtcNow
            };

            var created = await _riderRepository.AddAsync(rider);
            _logger.LogInformation($"Rider registered: {created.Id}");

            return Ok(new { riderId = created.Id, message = "Rider registered successfully" });
        }

        [HttpGet("{riderId}")]
        public async Task<IActionResult> GetRider(Guid riderId)
        {
            var rider = await _riderRepository.GetByIdAsync(riderId);
            if (rider == null)
                return NotFound();

            return Ok(new
            {
                rider.Id,
                rider.Name,
                rider.Email,
                rider.PhoneNumber
            });
        }
    }

}
