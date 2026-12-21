using DamageAssessmentApi.Contracts;
using DamageAssessmentApi.Data;
using DamageAssessmentApi.Models;
using Microsoft.EntityFrameworkCore;

namespace DamageAssessmentApi.Services
{
    public class RoutingService
    {
        private readonly AppDbContext _dbContext;

        public RoutingService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<RoutingResult> CalculateAsync(
            AssessmentRequest request,
            int corporationId,
            CancellationToken cancellationToken = default)
        {
           
            if (request.IsEmergency)
            {
                return ExpertReview("Emergency");
            }
            var threshold = await GetOrgThreshold(corporationId, request.CountryCode, cancellationToken);

            if (request.EstimatedDamageAmount >= threshold)
            {
                return ExpertReview("ThresholdExceeded");
            }

            // RULE 3: Always expert damage type
            var requiresExpert = await _dbContext.CorporationDamageTypes
                .AsNoTracking()
                .AnyAsync(c =>
                    c.CorporationId == corporationId &&
                    c.DamageType.Name == request.DamageType,
                    cancellationToken);

            if (requiresExpert)
            {
                return ExpertReview("ExpertDamageType");
            }

            // Check documents
            var documents = request.Documents ?? [];

            var hasDamagePhoto = documents.Contains(
                "DamagePhoto",
                StringComparer.Ordinal);

            var hasEstimateOrInvoice =
                documents.Contains(
                    "Invoice",
                    StringComparer.Ordinal)
                ||
                documents.Contains(
                    "CostEstimate",
                    StringComparer.Ordinal);

            // RULE 4: Required documents present
            if (hasDamagePhoto && hasEstimateOrInvoice)
            {
                return new RoutingResult(
                    "AutomaticReview",
                    "RequiredDocumentsPresent",
                    new List<string>());
            }

            // RULE 5: Manual review
            var missingDocuments = new List<string>();

            if (!hasDamagePhoto)
            {
                missingDocuments.Add("DamagePhoto");
            }

            if (!hasEstimateOrInvoice)
            {
                missingDocuments.Add("InvoiceOrCostEstimate");
            }

            return new RoutingResult(
                "ManualReview",
                "MissingRequiredDocuments",
                missingDocuments);
        }

        private async Task<decimal> GetOrgThreshold(int corporationId, string countryCode, CancellationToken cancellationToken)
        {
            var corporate = await _dbContext.Corporations
                .AsNoTracking()
               .Where(c =>
                   c.Id == corporationId)
               .SingleOrDefaultAsync(cancellationToken);


            if (corporate == null)
            {
                throw new InvalidOperationException(
                    "Corporate configuration not found.");
            }
            var country = await _dbContext.Countries
                    .AsNoTracking()
                    .Where(c =>
                        c.Code == countryCode)
                    .SingleOrDefaultAsync(cancellationToken);

            if (country == null)
            {
                throw new InvalidOperationException(
                    "Country configuration not found.");
            }

            if (corporate.OverrideCountryCode != countryCode)
            {
                return country.ExpertThreshold;
            }
            else
            {
                return corporate.OverrideThreshold ?? country.ExpertThreshold;
            }
            
        }

        private static RoutingResult ExpertReview(string reason)
        {
            return new RoutingResult(
                "ExpertReview",
                reason,
                new List<string>());
        }
    }
}
