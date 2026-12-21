namespace DamageAssessmentApi.Models
{
    public class DamageClaim
    {
        public Guid Id { get; set; }
        public int Version { get; set; } = 1;
        public int CorporationId { get; set; }

        public string ExternalOrderId { get; set; } = string.Empty;

        public int CountryId { get; set; }

        public int DamageTypeId { get; set; }

        public decimal EstimatedDamageAmount { get; set; }

        public DateOnly IncidentDate { get; set; }

        public bool IsEmergency { get; set; }

        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public Country Country { get; set; } = null!;

        public DamageType DamageType { get; set; } = null!;
        public ICollection<ClaimDocument> Documents { get; set; }
        = new List<ClaimDocument>();
        public string Route { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string RoutingReason { get; set; } = string.Empty;
        public ICollection<ClaimHistory> History { get; set; } = new List<ClaimHistory>();
    }
}
