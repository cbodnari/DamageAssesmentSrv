namespace DamageAssessmentApi.Models
{
    public class Corporation
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ApiKeyHash { get; set; } = string.Empty;
        public String? OverrideCountryCode { get; set; } = string.Empty;
        public decimal? OverrideThreshold { get; set; }
        public bool IsActive { get; set; } = true;
        public ICollection<DamageClaim> ExpertClaims { get; set; } = new List<DamageClaim>();
        public string? WebhookUrl { get; set; }
    }
}
