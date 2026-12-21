namespace DamageAssessmentApi.Models
{
    public class ClaimHistory
    {
        public long Id { get; set; }
        public Guid ClaimId { get; set; }
        public int CorporationId { get; set; }
        public string ExternalOrderId { get; set; } = string.Empty;
        public int CountryId { get; set; }
        public int DamageTypeId { get; set; }
        public decimal EstimatedDamageAmount { get; set; }
        public DateOnly IncidentDate { get; set; }
        public bool IsEmergency { get; set; }
        public string Route { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string RoutingReason { get; set; } = string.Empty;
        public int Version { get; set; }
        public string Action { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? ClaimUpdatedAtUtc { get; set; }
        public ICollection<ClaimDocumentHistory> Documents
        { get; set; } = new List<ClaimDocumentHistory>();

        public DamageClaim Claim { get; set; } = null!;
    }
}
