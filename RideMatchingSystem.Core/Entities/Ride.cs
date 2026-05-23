namespace RideMatchingSystem.Core.Entities
{
    public enum RideStatus
    {
        Pending = 0,
        Searching = 1,
        Accepted = 2,
        DriverArrived = 3,
        InProgress = 4,
        Completed = 5,
        Cancelled = 6,
        NoDriversFound = 7
    }

    public class Ride : BaseEntity
    {
        public Guid RiderId { get; set; }
        public Guid? DriverId { get; set; }
        public double PickupLatitude { get; set; }
        public double PickupLongitude { get; set; }
        public double DropoffLatitude { get; set; }
        public double DropoffLongitude { get; set; }
        public string PickupAddress { get; set; } = string.Empty;
        public string DropoffAddress { get; set; } = string.Empty;
        public RideStatus Status { get; set; }
        public decimal EstimatedFare { get; set; }
        public decimal? FinalFare { get; set; }
        public double? DistanceInKm { get; set; }
        public int? DurationInMinutes { get; set; }
        public DateTime? RequestedAt { get; set; }
        public DateTime? AcceptedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string? CancellationReason { get; set; }

        // Navigation properties
        public Rider Rider { get; set; } = null!;
        public Driver? Driver { get; set; }
    }
}
