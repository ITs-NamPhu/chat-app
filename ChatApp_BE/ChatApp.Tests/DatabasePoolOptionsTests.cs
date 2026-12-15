using ChatApp.Infrastructure;
using ChatApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ChatApp.Tests;

public class DatabasePoolOptionsTests
{
    private const string ConnectionString =
        "Host=localhost;Port=5432;Database=chat_test;Username=test;Password=test";

    private static ServiceProvider BuildProvider(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void AddInfrastructure_applies_configured_pool_settings()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = ConnectionString,
            ["Database:Pool:MinPoolSize"] = "3",
            ["Database:Pool:MaxPoolSize"] = "17",
            ["Database:Pool:ConnectionIdleLifetimeSeconds"] = "120",
            ["Database:Pool:ConnectionPruningIntervalSeconds"] = "5",
            ["Database:Pool:ConnectionTimeoutSeconds"] = "9",
            ["Database:Pool:CommandTimeoutSeconds"] = "45"
        });

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        var builder = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());

        Assert.Equal(3, builder.MinPoolSize);
        Assert.Equal(17, builder.MaxPoolSize);
        Assert.Equal(120, builder.ConnectionIdleLifetime);
        Assert.Equal(5, builder.ConnectionPruningInterval);
        Assert.Equal(9, builder.Timeout);
        Assert.Equal(45, builder.CommandTimeout);
    }

    [Fact]
    public void AddInfrastructure_uses_safe_pool_defaults_when_section_missing()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = ConnectionString
        });

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        var builder = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());

        Assert.Equal(2, builder.MinPoolSize);
        Assert.Equal(20, builder.MaxPoolSize);
        Assert.Equal(300, builder.ConnectionIdleLifetime);
        Assert.Equal(10, builder.ConnectionPruningInterval);
        Assert.Equal(15, builder.Timeout);
        Assert.Equal(30, builder.CommandTimeout);
    }

    [Fact]
    public void AddInfrastructure_rejects_min_pool_larger_than_max_pool()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            BuildProvider(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                ["Database:Pool:MinPoolSize"] = "30",
                ["Database:Pool:MaxPoolSize"] = "10"
            }));

        Assert.Contains("Database:Pool", exception.Message);
    }
}
