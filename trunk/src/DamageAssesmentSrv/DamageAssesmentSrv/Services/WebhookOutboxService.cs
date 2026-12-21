using DamageAssessmentApi.Data;
using System.Text.Json;
using DamageAssessmentApi.Models;

namespace DamageAssessmentApi.Services
{
    /// <summary>
    /// Manages the creation and persistence of webhook events triggered by claim changes.
    /// </summary>
    public class WebhookOutboxService
    {
        private readonly AppDbContext _dbContext;
        public WebhookOutboxService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public void AddEvent(
            DamageClaim claim,
            string eventType)
        {
            
            var eventId = Guid.NewGuid();

            var payload = new
            {
                eventId,
                eventType,
                externalOrderId = claim.ExternalOrderId,
                claimId = claim.Id,
                status = claim.Status,
                route = claim.Route,
                routingReason = claim.RoutingReason,
                version = claim.Version,
                occurredAtUtc = DateTime.UtcNow
            };

            _dbContext.WebhookOutboxes.Add(
                new WebhookOutbox
                {
                    EventId = eventId,
                    ClaimId = claim.Id,
                    CorporationId = claim.CorporationId,
                    ClaimVersion = claim.Version,
                    EventType = eventType,
                    Status = "Pending"
                });
        }
    }
}
