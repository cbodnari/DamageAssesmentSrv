using DamageAssessmentApi.Contracts;
using DamageAssessmentApi.Data;
using DamageAssessmentApi.Models;
using DamageAssessmentApi.Services;
using DamageAssessmentApi.Validator;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DamageAssessmentApi.Controllers
{
    [ApiController]
    [Route("api/claims")]
    public class AssessmentRequestsController : ControllerBase
    {
        private readonly AssessmentRequestValidator _validator;
        private readonly ApiKeyValidator _apiKeyValidator;
        private readonly ReferenceDataService _referenceData;
        private readonly AppDbContext _dbContext;

        public AssessmentRequestsController(
            AssessmentRequestValidator validator,
            ApiKeyValidator apiKeyValidator,
            AppDbContext dbContext,
            ReferenceDataService referenceData)
        {
            _validator = validator;
            _apiKeyValidator = apiKeyValidator;
            _referenceData = referenceData;
            _dbContext = dbContext;
        }
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] AssessmentRequest request,
            [FromHeader(Name = "X-Api-Key")] string? apiKey,
            CancellationToken cancellationToken)
        {
           
            var corporationId = await _apiKeyValidator.ValidateAsync(
                apiKey,
                cancellationToken);

            if (corporationId == null)
            {
                return Unauthorized(new
                {
                    error = "Invalid or missing API key."
                });
            }

            var errors = await _validator.Validate(request, 
                corporationId.Value,
                cancellationToken);

            if (errors.Any())
            {
                return BadRequest(errors);
            }

            var country = await _referenceData.GetCountryAsync(
                request.CountryCode,
                cancellationToken);

            if (country == null )
            {
                return BadRequest(new
                {
                    errors = new[] { "Invalid country." }
                });
            }
            var damageType = await _referenceData.GetDamageTypeAsync(
                request.DamageType,
                cancellationToken);

            if ( damageType == null)
            {
                return BadRequest(new
                {
                    errors = new[] { "Invalid damage type." }
                });
            }

            var claim = new DamageClaim
            {
                Id = Guid.NewGuid(),
                CorporationId = corporationId.Value,
                ExternalOrderId = request.ExternalOrderId,
                CountryId = country.Id,
                DamageTypeId = damageType.Id,
                EstimatedDamageAmount = request.EstimatedDamageAmount,
                IncidentDate = request.IncidentDate,
                IsEmergency = request.IsEmergency,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };

            var documentTypes = await _dbContext.DocumentTypes
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            foreach (var documentName in request.Documents ?? [])
            {
                var documentType = documentTypes
                    .First(d => d.Name == documentName);

                claim.Documents.Add(new ClaimDocument
                {
                    Id = Guid.NewGuid(),
                    ClaimId = claim.Id,
                    DocumentTypeId = documentType.Id
                });
            }
            _dbContext.Claims.Add(claim);

            await _dbContext.SaveChangesAsync(cancellationToken);
            Response.Headers.ETag = $"\"{claim.Version}\"";
            return Created(
                $"/api/assessment-requests/{claim.Id}",
                new
                {
                    id = claim.Id,
                    externalOrderId = claim.ExternalOrderId,
                    status = claim.Status,
                    route = claim.Route,
                    routingReason = claim.RoutingReason,
                    createdAtUtc = claim.CreatedAtUtc,
                    updatedAtUtc = claim.UpdatedAtUtc
                }
            );
        }
    }
}
