using ChatApp.Application.InterfacesService;
using Microsoft.Extensions.Configuration;

namespace ChatApp.Infrastructure.Services
{
    public class RefreshTokenSettings : IRefreshTokenSettings
    {
        private readonly IConfiguration _configuration;

        public RefreshTokenSettings(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public TimeSpan RefreshTokenLifetime
        {
            get
            {
                var days = _configuration.GetValue("Jwt:RefreshTokenExpireDays", 7);
                return TimeSpan.FromDays(days > 0 ? days : 7);
            }
        }
    }
}
