namespace DamageAssessmentApi.Models
{
    public class CorporationExpertDamageType
    {
        public int CorporationId { get; set; }
        public int DamageTypeId { get; set; }
        public Corporation Corporation { get; set; } = null!;
        public DamageType DamageType { get; set; } = null!;
    }
}
