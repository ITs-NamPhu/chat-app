using ChatApp.Application.InterfacesService;
using ChatApp.Infrastructure.Services;
using Microsoft.Extensions.Configuration;

namespace ChatApp.Tests;

public class RefreshTokenSettingsTests
{
    [Fact]
    public void RefreshTokenLifetime_defaults_to_seven_days()
    {
        IRefreshTokenSettings settings = new RefreshTokenSettings(new ConfigurationBuilder().Build());

        Assert.Equal(TimeSpan.FromDays(7), settings.RefreshTokenLifetime);
    }

    [Fact]
    public void RefreshTokenLifetime_reads_configured_days()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:RefreshTokenExpireDays"] = "30"
            })
            .Build();

        IRefreshTokenSettings settings = new RefreshTokenSettings(config);

        Assert.Equal(TimeSpan.FromDays(30), settings.RefreshTokenLifetime);
    }
}
