using DamageAssessmentApi.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace DamageAssessmentApi.Validator
{
    public class ApiKeyValidator
    {
        private readonly AppDbContext _dbContext;

        public ApiKeyValidator(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<int?> ValidateAsync(string? apiKey,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                return null;

            var hash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(apiKey)));

            var key = await _dbContext.Corporations
                .AsNoTracking()
                .SingleOrDefaultAsync(k =>
                    k.ApiKeyHash == hash &&
                    k.IsActive,
                    cancellationToken);

            
            return key?.Id;
        }
    }
}
