using DamageAssessmentApi.Contracts;
using DamageAssessmentApi.Data;
using Microsoft.EntityFrameworkCore;

namespace DamageAssessmentApi.Validator
{
    public class AssessmentRequestValidator
    {
        private readonly AppDbContext _dbContext;

        public AssessmentRequestValidator(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }
        public async Task<List<string>>  Validate(AssessmentRequest request, 
            int corporationId,            
            CancellationToken cancellationToken = default)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(request.ExternalOrderId))
            {
                errors.Add("ExternalOrderId is required.");
            }

            if (request.ExternalOrderId?.Trim().Length > 64)
            {
                errors.Add("ExternalOrderId must be at most 64 characters.");
            }

            var normalizedOrderId = request?.ExternalOrderId?.Trim();

            var existingClaim = await _dbContext.Claims
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.CorporationId == corporationId &&
                    c.ExternalOrderId == normalizedOrderId,
                    cancellationToken);

            if (existingClaim != null)
            {
                errors.Add("An assessment request already exists for this corporation and externalOrderId.");
            }
            if(errors.Any())
            {
                return errors;
            }
            var documents = request?.Documents ?? new List<string>();

            // Maximum 20 documents
            if (documents.Count > 20)
            {
                errors.Add("Documents must contain at most 20 entries.");
            }

            if (errors.Any())
            {
                return errors;
            }
            // Load allowed document types from database
            var allowedDocuments = await _dbContext.DocumentTypes
                .AsNoTracking()
                .Select(d => d.Name)
                .ToListAsync(cancellationToken);

            // Validate every document
            foreach (var document in documents)
            {
                if (document == null ||
                    !allowedDocuments.Contains(
                        document,
                        StringComparer.Ordinal))
                {
                    errors.Add($"Invalid document type: {document ?? "null"}.");
                }
            }
            return errors;
        }
    }
}
