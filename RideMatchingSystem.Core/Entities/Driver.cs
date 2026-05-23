namespace RideMatchingSystem.Core.Entities
{
    public class Driver : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string VehicleNumber { get; set; } = string.Empty;
        public string VehicleModel { get; set; } = string.Empty;
        public bool IsOnline { get; set; }
        public bool IsAvailable { get; set; }
        public double CurrentLatitude { get; set; }
        public double CurrentLongitude { get; set; }
        public double? Rating { get; set; }
        public int TotalRides { get; set; }
        public DateTime? LastLocationUpdate { get; set; }

        // Navigation property
        public ICollection<Ride> Rides { get; set; } = new List<Ride>();
    }
}
