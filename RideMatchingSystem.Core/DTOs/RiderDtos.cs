namespace RideMatchingSystem.Core.DTOs
{
    public class RiderRegisterDto
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
    }

    public class RideRequestDto
    {
        public Guid RiderId { get; set; }
        public double PickupLatitude { get; set; }
        public double PickupLongitude { get; set; }
        public double DropoffLatitude { get; set; }
        public double DropoffLongitude { get; set; }
        public string PickupAddress { get; set; } = string.Empty;
        public string DropoffAddress { get; set; } = string.Empty;
    }

    public class RideResponseDto
    {
        public Guid RideId { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal EstimatedFare { get; set; }
        public DriverResponseDto? MatchedDriver { get; set; }
        public DateTime? EstimatedArrival { get; set; }
    }

    public class RideStatusResponseDto
    {
        public Guid RideId { get; set; }
        public string Status { get; set; } = string.Empty;
        public DriverResponseDto? Driver { get; set; }
        public decimal? Fare { get; set; }
        public DateTime? EstimatedArrival { get; set; }
        public double? DriverDistanceKm { get; set; }
    }
}
