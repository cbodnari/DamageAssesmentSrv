using DamageAssessmentApi.Data;
using DamageAssessmentApi.Models;
using Microsoft.EntityFrameworkCore;

namespace DamageAssessmentApi.Services
{
    public class ReferenceDataService
    {
        private readonly AppDbContext _dbContext;

        public ReferenceDataService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<Country?> GetCountryAsync(
            string countryCode,
            CancellationToken cancellationToken)
        {
            return await _dbContext.Countries
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    c => c.Code == countryCode,
                    cancellationToken);
        }

        public async Task<DamageType?> GetDamageTypeAsync(
            string damageType,
            CancellationToken cancellationToken)
        {
            return await _dbContext.DamageTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    d => d.Name == damageType,
                    cancellationToken);
        }
    }
}
