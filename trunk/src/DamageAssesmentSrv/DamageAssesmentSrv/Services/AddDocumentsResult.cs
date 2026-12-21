using DamageAssessmentApi.Models;
namespace DamageAssessmentApi.Services
{
    public enum AddDocumentsOutcome
    {
        Updated,
        NotFound,
        Conflict,
        ValidationError,
        PreconditionFailed
    }

    public record AddDocumentsResult(
        AddDocumentsOutcome Outcome,
        DamageClaim? Claim = null,
        string? Error = null);
}
