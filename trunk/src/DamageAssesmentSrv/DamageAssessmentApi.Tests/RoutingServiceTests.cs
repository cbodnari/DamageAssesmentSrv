using NUnit.Framework;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using DamageAssessmentApi.Data;
using DamageAssessmentApi.Models;
using DamageAssessmentApi.Contracts;
using DamageAssessmentApi.Services;


[TestFixture]
public class RoutingServiceTests
{
   

    [Test]
    public async Task EmergencyClaim_ShouldRouteToExpertReview()
    {
        // Arrange
        var request = new AssessmentRequest
        {
            ExternalOrderId = "TEST-001",
            CountryCode = "DE",
            DamageType = "Water",
            EstimatedDamageAmount = 1000,
            IncidentDate = new DateOnly(2026, 12, 1),
            IsEmergency = true,
            Documents = new List<string>()
        };

        // Emergency returns before accessing the database.
        var service = new RoutingService(null!);

        // Act
        var result = await service.CalculateAsync(
            request,
            corporationId: 1);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(
                result.Route,
                Is.EqualTo("ExpertReview"));

            Assert.That(
                result.RoutingReason,
                Is.EqualTo("Emergency"));

            Assert.That(
                result.MissingDocuments,
                Is.Empty);
        });
    }
    [Test]
    public async Task ThresholdExceeded_ShouldRouteToExpertReview()
    {
        var (db, connection) = await CreateTestDatabaseAsync();

        await using (connection)
        await using (db)
        {
            // Arrange
            var request = new AssessmentRequest
            {
                ExternalOrderId = "TEST-THRESHOLD",
                CountryCode = "DE",
                Currency = "EUR",
                DamageType = "Water",
                EstimatedDamageAmount = 6000,
                IncidentDate = new DateOnly(2026, 12, 1),
                IsEmergency = false,
                Documents = new List<string>()
            };

            var service = new RoutingService(db);

            // Act
            var result = await service.CalculateAsync(
                request,
                corporationId: 2);

            // Assert
            Assert.That(
                result.Route,
                Is.EqualTo("ExpertReview"));
        }
    }

    [Test]
    public async Task FireDamage_ShouldAlwaysRouteToExpertReview()
    {
        var (db, connection) = await CreateTestDatabaseAsync();

        await using (connection)
        await using (db)
        {
            // Arrange
            var request = new AssessmentRequest
            {
                ExternalOrderId = "TEST-FIRE",
                CountryCode = "DE",
                Currency = "EUR",
                DamageType = "Fire",
                EstimatedDamageAmount = 1000,
                IncidentDate = new DateOnly(2026, 12, 1),
                IsEmergency = false,
                Documents = new List<string>()
            };

            var service = new RoutingService(db);
            var expertConfigExists = await db.CorporationDamageTypes
                .AnyAsync(x =>
                    x.CorporationId == 1 &&
                    x.DamageTypeId == 2 );

            Assert.That(
                expertConfigExists,
                Is.True,
                "Fire must be configured as AlwaysExpert for Corporation A.");

            // Act
            var result = await service.CalculateAsync(
                request,
                corporationId: 1);

            // Assert
            Assert.That(
                result.Route,
                Is.EqualTo("ExpertReview"));
        }
    }

    [Test]
    public async Task MissingDocuments_ShouldRouteToManualReview()
    {
        var (db, connection) = await CreateTestDatabaseAsync();

        await using (connection)
        await using (db)
        {
            // Arrange
            var request = new AssessmentRequest
            {
                ExternalOrderId = "TEST-MISSING-DOCS",
                CountryCode = "DE",
                Currency = "EUR",
                DamageType = "Water",
                EstimatedDamageAmount = 1000,
                IncidentDate = new DateOnly(2026, 12, 1),
                IsEmergency = false,
                Documents = new List<string>
            {
                "DamagePhoto"
            }
            };

            var service = new RoutingService(db);

            // Act
            var result = await service.CalculateAsync(
                request,
                corporationId: 1);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(
                    result.Route,
                    Is.EqualTo("ManualReview"));

                Assert.That(
                    result.MissingDocuments,
                    Does.Contain("InvoiceOrCostEstimate"));
            });
        }
    }

    private static async Task<(
       AppDbContext Db,
       SqliteConnection Connection)> CreateTestDatabaseAsync()
    {
        var connection = new SqliteConnection(
            "Data Source=:memory:");

        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new AppDbContext(options);

        try
        {
            // Create the database schema and seed data.
            // Temporarily disable FK enforcement because
            // CorporationExpertDamageType references corporations
            // that are inserted immediately afterwards.

            await db.Database.ExecuteSqlRawAsync(
                "PRAGMA foreign_keys = OFF;");

            await db.Database.EnsureCreatedAsync();

            // Insert corporations
            db.Corporations.AddRange(
                new Corporation
                {
                    Id = 1,
                    Name = "Insurance Company A",
                    ApiKeyHash = new string('a', 64),
                    IsActive = true
                },
                new Corporation
                {
                    Id = 2,
                    Name = "Insurance Company B",
                    ApiKeyHash = new string('b', 64),
                    IsActive = true,
                    OverrideCountryCode = "DE",
                    OverrideThreshold = 5000
                }
            );
            await db.SaveChangesAsync();

            var fire = await db.DamageTypes.SingleAsync(x => x.Name == "Fire");

            bool exists = await db
                .Set<CorporationExpertDamageType>()
                .AnyAsync(x =>
                    x.CorporationId == 1 &&
                    x.DamageTypeId == fire.Id);

            if (!exists)
            {
                db.Set<CorporationExpertDamageType>().Add(
                    new CorporationExpertDamageType
                    {
                        CorporationId = 1,
                        DamageTypeId = fire.Id
                    });

                await db.SaveChangesAsync();
            }
            return (db, connection);
        }
        catch
        {
            await db.DisposeAsync();
            await connection.DisposeAsync();
            throw;
        }
    }
}