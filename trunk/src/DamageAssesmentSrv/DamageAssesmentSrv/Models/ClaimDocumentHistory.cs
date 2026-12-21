namespace DamageAssessmentApi.Models
{
    public class ClaimDocumentHistory
    {
        public long Id { get; set; }
        public long ClaimHistoryId { get; set; }
        public int DocumentTypeId { get; set; }
        public ClaimHistory ClaimHistory { get; set; } = null!;
        public DocumentType DocumentType { get; set; } = null!;
    }
}
