using DamageAssessmentApi.Contracts;
using DamageAssessmentApi.Data;
using DamageAssessmentApi.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;


namespace DamageAssessmentApi.Services
{
    public class AssessmentService
    {
        private readonly AppDbContext _dbContext;
        private readonly ReferenceDataService _referenceData;
        private readonly RoutingService _routingService;

        public AssessmentService(
            AppDbContext dbContext,
            ReferenceDataService referenceData,
            RoutingService routingService)
        {
            _dbContext = dbContext;
            _referenceData = referenceData;
            _routingService = routingService;
        }

        public async Task<CreateAssessmentResult> CreateAsync(
            AssessmentRequest request,
            int corporationId,
            CancellationToken cancellationToken = default)
        {
            var externalOrderId = request.ExternalOrderId.Trim();

            var existing = await _dbContext.Claims
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    c => c.CorporationId == corporationId &&
                         c.ExternalOrderId == externalOrderId,
                    cancellationToken);

            if (existing != null)
            {
                return CompareExisting(existing, request);
            }

            // 3. Resolve reference data
            var country = await _dbContext.Countries
                .SingleAsync(
                    c => c.Code == request.CountryCode,
                    cancellationToken);

            var damageType = await _dbContext.DamageTypes
                .SingleAsync(
                    d => d.Name == request.DamageType,
                    cancellationToken);

            var routing = await _routingService.CalculateAsync(
                request,
                corporationId,
                cancellationToken);

            var now = DateTime.UtcNow;

            var claim = new DamageClaim
            {
                Id = Guid.NewGuid(),
                CorporationId = corporationId,
                ExternalOrderId = externalOrderId,
                CountryId = country.Id,
                DamageTypeId = damageType.Id,
                EstimatedDamageAmount = request.EstimatedDamageAmount,
                IncidentDate = request.IncidentDate,
                IsEmergency = request.IsEmergency,
                Route = routing.Route,
                RoutingReason = routing.RoutingReason,
                Status = routing.Route == "ManualReview"
                    ? "AwaitingDocuments"
                    : "Open",
                Version = 1,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            var documentTypes = await _dbContext.DocumentTypes
                .AsNoTracking()
                .ToDictionaryAsync(
                    d => d.Name,
                    d => d.Id,
                    StringComparer.Ordinal,
                    cancellationToken);

            foreach (var documentName in request.Documents ?? [])
            {
                claim.Documents.Add(new ClaimDocument
                {
                    Id = Guid.NewGuid(),
                    ClaimId = claim.Id,
                    DocumentTypeId = documentTypes[documentName]
                });
            }

           
            try
            {
                _dbContext.Claims.Add(claim);

                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException pg &&
                      pg.SqlState == PostgresErrorCodes.UniqueViolation &&
                      pg.ConstraintName ==
                          "IX_Claims_Corporation_ExternalOrderId")
            {
                // Another request created the same order concurrently.
                _dbContext.Entry(claim).State = EntityState.Detached;

                foreach (var document in claim.Documents)
                {
                    _dbContext.Entry(document).State =
                        EntityState.Detached;
                }

                var concurrentClaim = await _dbContext.Claims
                    .AsNoTracking()
                    .Include(c => c.Documents)
                        .ThenInclude(d => d.DocumentType)
                    .SingleAsync(c =>
                        c.CorporationId == corporationId &&
                        c.ExternalOrderId == externalOrderId,
                        cancellationToken);

                return CompareExisting(
                    concurrentClaim,
                    request);
            }

            return new CreateAssessmentResult(
                claim,
                AssessmentCreateOutcome.Created);
        }

        private static CreateAssessmentResult CompareExisting(
            DamageClaim existing,
            AssessmentRequest request)
        {

            bool equivalent =
                existing.Country.Code == request.CountryCode
                && existing.Country.Currency == request.Currency
                && existing.EstimatedDamageAmount ==
                   request.EstimatedDamageAmount
                && existing.DamageType.Name == request.DamageType
                && existing.IncidentDate == request.IncidentDate
                && existing.IsEmergency == request.IsEmergency;

            return new CreateAssessmentResult(
                existing,
                equivalent
                    ? AssessmentCreateOutcome.Existing
                    : AssessmentCreateOutcome.Conflict);
        }
    }
}
