using System.Collections.Concurrent;
using ChatApp.Application.InterfacesService;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;

namespace ChatApp.Infrastructure.Services
{
    public class RedisUnreadCountCache : IUnreadCountCache
    {
        private const int DefaultTtlMinutes = 5;
        private readonly IDistributedCache _cache;
        private readonly DistributedCacheEntryOptions _entryOptions;

        public RedisUnreadCountCache(IDistributedCache cache, IConfiguration configuration)
        {
            _cache = cache;
            var ttlMinutes = configuration.GetValue<int?>("Redis:UnreadCacheTtlMinutes") ?? DefaultTtlMinutes;
            if (ttlMinutes <= 0)
            {
                ttlMinutes = DefaultTtlMinutes;
            }

            _entryOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(ttlMinutes)
            };
        }

        public async Task<Dictionary<long, int>> GetManyAsync(long userId, IReadOnlyCollection<long> conversationIds)
        {
            var result = new ConcurrentDictionary<long, int>();

            await Task.WhenAll(conversationIds.Distinct().Select(async conversationId =>
            {
                var value = await _cache.GetStringAsync(BuildKey(userId, conversationId));
                if (int.TryParse(value, out var count))
                {
                    result[conversationId] = count;
                }
            }));

            return new Dictionary<long, int>(result);
        }

        public async Task SetManyAsync(long userId, IReadOnlyDictionary<long, int> counts)
        {
            await Task.WhenAll(counts.Select(entry =>
                _cache.SetStringAsync(BuildKey(userId, entry.Key), entry.Value.ToString(), _entryOptions)));
        }

        public async Task IncrementAsync(long userId, long conversationId)
        {
            var key = BuildKey(userId, conversationId);
            var value = await _cache.GetStringAsync(key);
            if (!int.TryParse(value, out var current))
            {
                // Key không tồn tại: bỏ qua để lần query kế tiếp tính lại từ DB.
                return;
            }

            await _cache.SetStringAsync(key, (current + 1).ToString(), _entryOptions);
        }

        public async Task RemoveManyAsync(long userId, IReadOnlyCollection<long> conversationIds)
        {
            await Task.WhenAll(conversationIds.Distinct().Select(conversationId =>
                _cache.RemoveAsync(BuildKey(userId, conversationId))));
        }

        private static string BuildKey(long userId, long conversationId)
            => $"chat:unread:{userId}:{conversationId}";
    }
}
