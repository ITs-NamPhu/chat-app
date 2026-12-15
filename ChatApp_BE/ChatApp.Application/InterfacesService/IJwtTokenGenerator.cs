using ChatApp.Domain.Models;
namespace ChatApp.Application.InterfacesService
{
    public interface IJwtTokenGenerator
    {
        string GenerateToken(User user);
    }
}