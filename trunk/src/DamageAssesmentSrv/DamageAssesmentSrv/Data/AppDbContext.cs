using DamageAssessmentApi.Models;
using DamageAssessmentApi.Services;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DamageAssessmentApi.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }
        public DbSet<Corporation> Corporations => Set<Corporation>();
        public DbSet<CorporationExpertDamageType> CorporationDamageTypes => Set<CorporationExpertDamageType>();
        public DbSet<Country> Countries => Set<Country>();
        public DbSet<DamageType> DamageTypes => Set<DamageType>();
        public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
        public DbSet<DamageClaim> Claims => Set<DamageClaim>();
        public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();
        //History tables
        public DbSet<ClaimHistory> ClaimHistories => Set<ClaimHistory>();
        public DbSet<ClaimDocumentHistory> ClaimDocumentHistories => Set<ClaimDocumentHistory>();
        //Webhook table
        public DbSet<WebhookOutbox> WebhookOutboxes => Set<WebhookOutbox>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Corporation>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.Property(x => x.ApiKeyHash)
                    .IsRequired()
                    .HasMaxLength(64);

                entity.HasIndex(x => x.ApiKeyHash)
                    .IsUnique()
                    .HasDatabaseName("IX_Corporations_ApiKeyHash");
            });

            modelBuilder.Entity<DamageClaim>()
                .HasIndex(x => new
                {
                    x.CorporationId,
                    x.ExternalOrderId
                })
                .IsUnique()
                .HasDatabaseName("IX_Claims_Corporation_ExternalOrderId");

            modelBuilder.Entity<DamageClaim>()
                .Property(c => c.Version)
                .IsConcurrencyToken();

            modelBuilder.Entity<CorporationExpertDamageType>(entity =>
            {
                entity.HasKey(x => new
                {
                    x.CorporationId,
                    x.DamageTypeId
                });

                entity.HasOne(x => x.Corporation)
                    .WithMany()
                    .HasForeignKey(x => x.CorporationId);

                entity.HasOne(x => x.DamageType)
                    .WithMany()
                    .HasForeignKey(x => x.DamageTypeId);
            });

            modelBuilder.Entity<ClaimHistory>(entity =>
            {
                entity.HasKey(h => h.Id);

                entity.HasOne(h => h.Claim)
                    .WithMany(c => c.History)
                    .HasForeignKey(h => h.ClaimId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(h => new
                {
                    h.ClaimId,
                    h.Version
                }).IsUnique();

                entity.Property(h => h.ExternalOrderId)
                    .HasMaxLength(64);

                entity.Property(h => h.Action)
                    .HasMaxLength(50);
            });
            // Relations for Claims History and claims hostory documents
            modelBuilder.Entity<ClaimDocumentHistory>(entity =>
            {
                entity.HasKey(d => d.Id);

                entity.HasOne(d => d.ClaimHistory)
                    .WithMany(h => h.Documents)
                    .HasForeignKey(d => d.ClaimHistoryId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.DocumentType)
                    .WithMany()
                    .HasForeignKey(d => d.DocumentTypeId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<DamageType>().HasData(
                new DamageType { Id = 1, Name = "Water" },
                new DamageType { Id = 2, Name = "Fire" },
                new DamageType { Id = 3, Name = "Storm" },
                new DamageType { Id = 4, Name = "Glass" },
                new DamageType { Id = 5, Name = "Other" }
            );

            modelBuilder.Entity<CorporationExpertDamageType>().HasData(
               new CorporationExpertDamageType
               {
                   CorporationId = 1,
                   DamageTypeId = 2
               },
                new CorporationExpertDamageType
                {
                    CorporationId = 2,
                    DamageTypeId = 2
                },
                new CorporationExpertDamageType
                {
                    CorporationId = 2,
                    DamageTypeId = 3
                }
            );

            modelBuilder.Entity<Country>().HasData(
                new Country
                {
                    Id = 1,
                    Code = "DE",
                    Currency = "EUR",
                    ExpertThreshold = 10000
                },
                new Country
                {
                    Id = 2,
                    Code = "AU",
                    Currency = "AUD",
                    ExpertThreshold = 12000
                },
                new Country
                {
                    Id = 3,
                    Code = "US",
                    Currency = "USD",
                    ExpertThreshold = 15000
                });


            modelBuilder.Entity<DocumentType>().HasData(
                new DocumentType { Id = 1, Name = "Invoice" },
                new DocumentType { Id = 2, Name = "CostEstimate" },
                new DocumentType { Id = 3, Name = "DamagePhoto" },
                new DocumentType { Id = 4, Name = "Other" }
            );

            modelBuilder.Entity<WebhookOutbox>(entity =>
                {
                    entity.HasKey(x => x.Id);

                    entity.HasIndex(x => x.EventId)
                        .IsUnique();

                    entity.HasIndex(x => new
                    {
                        x.Status,
                        x.NextAttemptAtUtc
                    });

                    entity.Property(x => x.Payload)
                        .HasColumnType("jsonb");

                    entity.Property(x => x.EventType)
                            .HasMaxLength(50);

                    entity.Property(x => x.Status)
                            .HasMaxLength(20);

                    entity.HasOne(x => x.Claim)
                            .WithMany()
                            .HasForeignKey(x => x.ClaimId)
                            .OnDelete(DeleteBehavior.Restrict);

                    entity.HasOne(x => x.Corporation)
                            .WithMany()
                            .HasForeignKey(x => x.CorporationId)
                            .OnDelete(DeleteBehavior.Restrict);
                });
        }
    }
}

