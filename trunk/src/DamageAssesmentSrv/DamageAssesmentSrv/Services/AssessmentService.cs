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
        private readonly ClaimHistoryService _historyService;
        private readonly WebhookOutboxService _webhookOutboxService;
        public AssessmentService(
            AppDbContext dbContext,
            ReferenceDataService referenceData,
            RoutingService routingService,
            ClaimHistoryService historyService,
            WebhookOutboxService webhookOutboxService)
        {
            _dbContext = dbContext;
            _referenceData = referenceData;
            _routingService = routingService;
            _historyService = historyService;
            _webhookOutboxService = webhookOutboxService;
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
                _historyService.SaveSnapshot(claim, "Create");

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

        public async Task<AddDocumentsResult> AddDocumentsAsync(
            string externalOrderId,
            int corporationId,
            List<string>? documents,
            string ifMatch,
            CancellationToken cancellationToken)
        {
            var claim = await _dbContext.Claims
                .Include(c => c.Documents)
                    .ThenInclude(d => d.DocumentType)
                .SingleOrDefaultAsync(
                    c => c.CorporationId == corporationId &&
                         c.ExternalOrderId == externalOrderId.Trim(),
                    cancellationToken);

            if (claim == null)
            {
                return new(
                    AddDocumentsOutcome.NotFound);
            }

            // Check ETag
            if (ifMatch != $"\"{claim.Version}\"")
            {
                return new(
                    AddDocumentsOutcome.PreconditionFailed);
            }

            // Check status
            if (claim.Status is "InReview" or "Completed" or "Cancelled")
            {
                return new(
                    AddDocumentsOutcome.Conflict,
                    claim,
                    "Documents cannot be added in the current status.");
            }

            if (claim.Status is not ("Open" or "AwaitingDocuments"))
            {
                return new(
                    AddDocumentsOutcome.Conflict,
                    claim,
                    "Document updates are not allowed in this status.");
            }

            // Validate documents
            if (documents == null || documents.Count == 0)
            {
                return new(
                    AddDocumentsOutcome.ValidationError,
                    claim,
                    "At least one document is required.");
            }

            // Maximum 20 entries, including duplicates
            if (claim.Documents.Count + documents.Count > 20)
            {
                return new(
                    AddDocumentsOutcome.ValidationError,
                    claim,
                    "Maximum 20 document entries allowed.");
            }

            var documentTypes = await _dbContext.DocumentTypes
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var typesByName = documentTypes.ToDictionary(
                d => d.Name,
                StringComparer.Ordinal);

            // Validate all entries before modifying the claim
            foreach (var name in documents)
            {
                if (string.IsNullOrWhiteSpace(name) ||
                    !typesByName.ContainsKey(name))
                {
                    return new(
                        AddDocumentsOutcome.ValidationError,
                        claim,
                        $"Invalid document type: {name}");
                }
            }

            // Add all documents, including duplicates
            foreach (var name in documents)
            {
                var documentType = typesByName[name];

                claim.Documents.Add(new ClaimDocument
                {
                    Id = Guid.NewGuid(),
                    ClaimId = claim.Id,
                    DocumentTypeId = documentType.Id,
                    DocumentType = documentType
                });
            }

            // In Open, do not change route or status
            if (claim.Status == "AwaitingDocuments")
            {
                var allDocumentNames = claim.Documents
                    .Select(d => d.DocumentType.Name)
                    .ToHashSet(StringComparer.Ordinal);

                bool hasPhoto =
                    allDocumentNames.Contains("DamagePhoto");

                bool hasEstimateOrInvoice =
                    allDocumentNames.Contains("Invoice") ||
                    allDocumentNames.Contains("CostEstimate");

                if (hasPhoto && hasEstimateOrInvoice)
                {
                    claim.Status = "Open";
                    claim.Route = "AutomaticReview";
                    claim.RoutingReason = "LateDocumentsCompleted";
                }
            }

            claim.Version++;
            claim.UpdatedAtUtc = DateTime.UtcNow;

            _historyService.SaveSnapshot(claim, "Add Documents");

            await _dbContext.SaveChangesAsync(cancellationToken);

            return new(
                AddDocumentsOutcome.Updated,
                claim);
        }
    }
}
