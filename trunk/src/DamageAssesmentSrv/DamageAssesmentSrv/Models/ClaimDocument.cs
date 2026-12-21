

namespace DamageAssessmentApi.Models
{
    public class ClaimDocument
    {
        public Guid Id { get; set; }
        public Guid ClaimId { get; set; }
        public int DocumentTypeId { get; set; }
        public DamageClaim Claim { get; set; } = null!;
        public DocumentType DocumentType { get; set; } = null!;
    }
}
