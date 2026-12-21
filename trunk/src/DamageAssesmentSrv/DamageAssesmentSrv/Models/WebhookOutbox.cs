namespace DamageAssessmentApi.Models
{
    /// <summary>
    /// Stores pending webhook notifications and ensures reliable delivery to insurance companies,
    /// including automatic retries when delivery fails.
    /// </summary>
    public class WebhookOutbox
    {
        public long Id { get; set; }
        public Guid EventId { get; set; } = Guid.NewGuid();
        public Guid ClaimId { get; set; }
        public int CorporationId { get; set; }
        public int ClaimVersion { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string Payload { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public int AttemptCount { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? SentAtUtc { get; set; }
        public DateTime? NextAttemptAtUtc { get; set; }
        public string? LastError { get; set; }
        // Navigation properties
        public DamageClaim Claim { get; set; } = null!;
        public Corporation Corporation { get; set; } = null!;
    }
}
