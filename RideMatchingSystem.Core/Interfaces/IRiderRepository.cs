using RideMatchingSystem.Core.Entities;

namespace RideMatchingSystem.Core.Interfaces
{
    public interface IRiderRepository : IRepository<Rider>
    {
        Task<Rider?> GetByEmailAsync(string email);
    }
}
