namespace ChatApp.Application.InterfacesService
{
    public interface IUnreadCountCache
    {
        Task<Dictionary<long, int>> GetManyAsync(long userId, IReadOnlyCollection<long> conversationIds);
        Task SetManyAsync(long userId, IReadOnlyDictionary<long, int> counts);
        Task IncrementAsync(long userId, long conversationId);
        Task RemoveManyAsync(long userId, IReadOnlyCollection<long> conversationIds);
    }
}
