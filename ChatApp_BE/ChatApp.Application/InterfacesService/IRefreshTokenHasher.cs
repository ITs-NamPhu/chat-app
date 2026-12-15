namespace ChatApp.Application.InterfacesService
{
    public interface IRefreshTokenHasher
    {
        string Hash(string rawToken);
    }
}
