namespace DamageAssessmentApi.Contracts
{
    public class AssessmentRequest
    {
        public Guid Id { get; set; }
        public string ExternalOrderId { get; set; } = string.Empty;
        public string CountryCode { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public decimal EstimatedDamageAmount { get; set; }
        public string DamageType { get; set; } = string.Empty;
        public DateOnly IncidentDate { get; set; }
        public bool IsEmergency { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public List<string> Documents { get; set; } = [];
    }
}
