using System.Security.Cryptography;
using System.Text;

namespace DamageAssessmentApi.Services
{
    public static class ApiKeyGenerator
    {
        

        public static string GenerateHash(string apiKey)
        {
            var bytes = Encoding.UTF8.GetBytes(apiKey);

            var hash = SHA256.HashData(bytes);

            return Convert.ToHexString(hash);
        }
    }
}
