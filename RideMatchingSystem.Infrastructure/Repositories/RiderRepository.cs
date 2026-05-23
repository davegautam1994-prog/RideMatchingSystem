using Microsoft.EntityFrameworkCore;
using RideMatchingSystem.Core.Entities;
using RideMatchingSystem.Core.Interfaces;
using RideMatchingSystem.Infrastructure.Data;

namespace RideMatchingSystem.Infrastructure.Repositories
{
    public class RiderRepository : Repository<Rider>, IRiderRepository
    {
        private readonly ApplicationDbContext _context;

        public RiderRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task<Rider?> GetByEmailAsync(string email)
        {
            return await _context.Riders.FirstOrDefaultAsync(r => r.Email == email);
        }
    }
}
