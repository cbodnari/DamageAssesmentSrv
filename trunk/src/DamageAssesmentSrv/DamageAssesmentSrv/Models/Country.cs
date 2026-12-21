namespace DamageAssessmentApi.Models
{
    public class Country
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public int ExpertThreshold { get; set; }

    }
}
