namespace DamageAssessmentApi.Services
{
    public record RoutingResult(
        string Route,
        string RoutingReason,
        List<string> MissingDocuments
    );
}
