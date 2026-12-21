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
    [Route("api/assessment-requests")]
    public class AssessmentRequestsController : ControllerBase
    {
        private readonly AssessmentRequestValidator _validator;
        private readonly ApiKeyValidator _apiKeyValidator;
        private readonly AssessmentService _assessmentService;
        private readonly RoutingService _routingService;
        private readonly ReferenceDataService _referenceData;
        private readonly AppDbContext _dbContext;

        public AssessmentRequestsController(
            AssessmentRequestValidator validator,
            ApiKeyValidator apiKeyValidator,
            AssessmentService assessmentService,
            RoutingService routingService,
            AppDbContext dbContext,
            ReferenceDataService referenceData)
        {
            _validator = validator;
            _apiKeyValidator = apiKeyValidator;
            _assessmentService = assessmentService;
            _routingService = routingService;
            _referenceData = referenceData;
            _dbContext = dbContext;
        }

        // POST: Create a new claim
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

            if (country == null)
            {
                return BadRequest(new
                {
                    errors = new[] { "Invalid country." }
                });
            }
            var damageType = await _referenceData.GetDamageTypeAsync(
                request.DamageType,
                cancellationToken);

            if (damageType == null)
            {
                return BadRequest(new
                {
                    errors = new[] { "Invalid damage type." }
                });
            }
            var result = await _assessmentService.CreateAsync(
               request,
               corporationId.Value,
               cancellationToken);

            if (result.Outcome == AssessmentCreateOutcome.Conflict)
            {
                return Conflict(new
                {
                    error = "ExternalOrderId exists with different data."
                });
            }

            var claim = result.Claim;

            Response.Headers.ETag = $"\"{claim.Version}\"";

            var response = new
            {
                id = claim.Id,
                externalOrderId = claim.ExternalOrderId,
                status = claim.Status,
                route = claim.Route,
                routingReason = claim.RoutingReason,
                createdAtUtc = claim.CreatedAtUtc,
                updatedAtUtc = claim.UpdatedAtUtc
            };

            if (result.Outcome == AssessmentCreateOutcome.Existing)
            {
                return Ok(result.Claim);
            }
            return Created($"/api/claims/{claim.Id}", response);
        }

        // POST: Add documents to an existing claim
        [HttpPost("{externalOrderId}/documents")]
        public async Task<IActionResult> AddDocuments(
            [FromRoute] string externalOrderId,
            [FromBody] AddDocumentsRequest request,
            [FromHeader(Name = "X-Api-Key")] string? apiKey,
            [FromHeader(Name = "If-Match")] string? ifMatch,
            CancellationToken cancellationToken)
        {
            var corporationId = await _apiKeyValidator.ValidateAsync(
                   apiKey,
                   cancellationToken);

            if (corporationId == null)
            {
                return Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(ifMatch))
            {
                return StatusCode(428, new
                {
                    error = "If-Match header is required."
                });
            }

            AddDocumentsResult result;

            try
            {
                result = await _assessmentService.AddDocumentsAsync(
                    externalOrderId,
                    corporationId.Value,
                    request.Documents,
                    ifMatch,
                    cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return StatusCode(412, new
                {
                    error = "The claim was modified concurrently."
                });
            }

            if (result.Outcome == AddDocumentsOutcome.NotFound)
                return NotFound();

            if (result.Outcome == AddDocumentsOutcome.PreconditionFailed)
                return StatusCode(412, new
                {
                    error = "ETag mismatch."
                });

            if (result.Outcome == AddDocumentsOutcome.Conflict)
                return Conflict(new
                {
                    error = result.Error
                });

            if (result.Outcome == AddDocumentsOutcome.ValidationError)
                return BadRequest(new
                {
                    error = result.Error
                });

            var claim = result.Claim!;

            Response.Headers.ETag = $"\"{claim.Version}\"";

            return Ok(new
            {
                id = claim.Id,
                externalOrderId = claim.ExternalOrderId,
                status = claim.Status,
                route = claim.Route,
                routingReason = claim.RoutingReason,
                documents = claim.Documents
                    .Select(d => d.DocumentType.Name)
                    .ToList(),
                version = claim.Version,
                updatedAtUtc = claim.UpdatedAtUtc
            });
        }
    }
}
