using DamageAssessmentApi.Data;
using DamageAssessmentApi.Models;

namespace DamageAssessmentApi.Services
{
    public class ClaimHistoryService
    {
        private readonly AppDbContext _dbContext;

        public ClaimHistoryService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }
        public void SaveSnapshot(DamageClaim claim, string action)
        {
            var history = new ClaimHistory
            {
                ClaimId = claim.Id,
                CorporationId = claim.CorporationId,
                ExternalOrderId = claim.ExternalOrderId,

                CountryId = claim.CountryId,
                DamageTypeId = claim.DamageTypeId,
                EstimatedDamageAmount = claim.EstimatedDamageAmount,
                IncidentDate = claim.IncidentDate,
                IsEmergency = claim.IsEmergency,

                Route = claim.Route,
                Status = claim.Status,
                RoutingReason = claim.RoutingReason,

                Version = claim.Version,
                Action = action,
                CreatedAtUtc = DateTime.UtcNow,
                ClaimUpdatedAtUtc = claim.UpdatedAtUtc,

                Documents = claim.Documents.Select(d =>
                    new ClaimDocumentHistory
                    {
                        DocumentTypeId = d.DocumentTypeId
                    }).ToList()
            };

            _dbContext.ClaimHistories.Add(history);
        }
    }
}
