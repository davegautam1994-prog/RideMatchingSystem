namespace RideMatchingSystem.Core.Entities
{
    public class Rider : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public double? DefaultPickupLatitude { get; set; }
        public double? DefaultPickupLongitude { get; set; }

        // Navigation property
        public ICollection<Ride> Rides { get; set; } = new List<Ride>();
    }
}
