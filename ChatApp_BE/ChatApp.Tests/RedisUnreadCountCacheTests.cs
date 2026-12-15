using ChatApp.Infrastructure.Services;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace ChatApp.Tests;

public class RedisUnreadCountCacheTests
{
    private static RedisUnreadCountCache CreateCache(IDistributedCache cache, int ttlMinutes = 5)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Redis:UnreadCacheTtlMinutes"] = ttlMinutes.ToString()
            })
            .Build();

        return new RedisUnreadCountCache(cache, configuration);
    }

    private static MemoryDistributedCache CreateMemoryCache()
        => new(Options.Create(new MemoryDistributedCacheOptions()));

    [Fact]
    public async Task SetManyAsync_then_GetManyAsync_roundtrips_counts()
    {
        var sut = CreateCache(CreateMemoryCache());

        await sut.SetManyAsync(1, new Dictionary<long, int> { [10] = 3, [11] = 0 });

        var result = await sut.GetManyAsync(1, new long[] { 10, 11, 12 });

        Assert.Equal(3, result[10]);
        Assert.Equal(0, result[11]);
        Assert.False(result.ContainsKey(12));
    }

    [Fact]
    public async Task GetManyAsync_only_returns_keys_of_requested_user()
    {
        var sut = CreateCache(CreateMemoryCache());

        await sut.SetManyAsync(1, new Dictionary<long, int> { [10] = 3 });
        await sut.SetManyAsync(2, new Dictionary<long, int> { [10] = 9 });

        var userOne = await sut.GetManyAsync(1, new long[] { 10 });
        var userTwo = await sut.GetManyAsync(2, new long[] { 10 });

        Assert.Equal(3, userOne[10]);
        Assert.Equal(9, userTwo[10]);
    }

    [Fact]
    public async Task RemoveManyAsync_removes_cached_counts()
    {
        var sut = CreateCache(CreateMemoryCache());
        await sut.SetManyAsync(1, new Dictionary<long, int> { [10] = 3 });

        await sut.RemoveManyAsync(1, new long[] { 10 });

        var result = await sut.GetManyAsync(1, new long[] { 10 });
        Assert.Empty(result);
    }

    [Fact]
    public async Task IncrementAsync_increments_existing_value()
    {
        var sut = CreateCache(CreateMemoryCache());
        await sut.SetManyAsync(1, new Dictionary<long, int> { [10] = 4 });

        await sut.IncrementAsync(1, 10);

        var result = await sut.GetManyAsync(1, new long[] { 10 });
        Assert.Equal(5, result[10]);
    }

    [Fact]
    public async Task IncrementAsync_does_not_create_key_when_missing()
    {
        var sut = CreateCache(CreateMemoryCache());

        await sut.IncrementAsync(1, 10);

        var result = await sut.GetManyAsync(1, new long[] { 10 });
        Assert.Empty(result);
    }
}
