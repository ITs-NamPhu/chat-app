using System.Security.Cryptography;
using System.Text;
using ChatApp.Application.InterfacesService;

namespace ChatApp.Infrastructure.Services
{
    public class Sha256RefreshTokenHasher : IRefreshTokenHasher
    {
        public string Hash(string rawToken)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)))
                .ToLowerInvariant();
        }
    }
}
