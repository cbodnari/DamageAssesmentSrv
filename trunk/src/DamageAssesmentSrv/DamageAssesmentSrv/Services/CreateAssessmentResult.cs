using DamageAssessmentApi.Models;

namespace DamageAssessmentApi.Services
{
    public enum AssessmentCreateOutcome
    {
        Created,
        Existing,
        Conflict
    }

    public record CreateAssessmentResult(
        DamageClaim Claim,
        AssessmentCreateOutcome Outcome);
}
