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
        public DbSet<CorporationExpertDamageType> CorporationDamageType => Set<CorporationExpertDamageType>();
        public DbSet<Country> Countries => Set<Country>();
        public DbSet<DamageType> DamageTypes => Set<DamageType>();
        public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
        public DbSet<DamageClaim> Claims => Set<DamageClaim>();
        public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();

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

            // Test API keys used for local development only.
            // Do not use these credentials in production.
            modelBuilder.Entity<Corporation>().HasData(
                new Corporation
                {
                    Id = 1,
                    Name = "Insurance Company A",
                    ApiKeyHash = ApiKeyGenerator.GenerateHash("A7F92D18C4E6B103F8A52D679C01E4B9"),
                    IsActive = true
                },
                new Corporation
                {
                    Id = 2,
                    Name = "Insurance Company B",
                    ApiKeyHash = ApiKeyGenerator.GenerateHash("B3E60A91D52F847CBA109E63F27D8054"),
                    IsActive = true,
                    Override = "DE threshold 5000"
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
        }
    }
}

