namespace ChatApp.Application.InterfacesService
{
    public interface IRefreshTokenSettings
    {
        TimeSpan RefreshTokenLifetime { get; }
    }
}
