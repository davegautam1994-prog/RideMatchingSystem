using Microsoft.EntityFrameworkCore;
using RideMatchingSystem.Core.Entities;
using RideMatchingSystem.Core.Interfaces;
using RideMatchingSystem.Infrastructure.Data;

namespace RideMatchingSystem.Infrastructure.Repositories
{
    public class RideRepository : Repository<Ride>, IRideRepository
    {
        private readonly ApplicationDbContext _context;

        public RideRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Ride>> GetRidesByRiderAsync(Guid riderId)
        {
            return await _context.Rides
                .Include(r => r.Driver)
                .Where(r => r.RiderId == riderId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Ride>> GetRidesByDriverAsync(Guid driverId)
        {
            return await _context.Rides
                .Include(r => r.Rider)
                .Where(r => r.DriverId == driverId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task<Ride?> GetActiveRideForDriverAsync(Guid driverId)
        {
            return await _context.Rides
                .FirstOrDefaultAsync(r => r.DriverId == driverId &&
                    r.Status != RideStatus.Completed &&
                    r.Status != RideStatus.Cancelled);
        }

        public async Task<Ride?> GetActiveRideForRiderAsync(Guid riderId)
        {
            return await _context.Rides
                .FirstOrDefaultAsync(r => r.RiderId == riderId &&
                    r.Status != RideStatus.Completed &&
                    r.Status != RideStatus.Cancelled &&
                    r.Status != RideStatus.NoDriversFound);
        }

        public async Task UpdateRideStatusAsync(Guid rideId, RideStatus status)
        {
            var ride = await GetByIdAsync(rideId);
            if (ride != null)
            {
                ride.Status = status;
                await UpdateAsync(ride);
            }
        }
    }
}
