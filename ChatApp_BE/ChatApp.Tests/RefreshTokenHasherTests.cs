using ChatApp.Application.InterfacesService;
using ChatApp.Infrastructure.Services;

namespace ChatApp.Tests;

public class RefreshTokenHasherTests
{
    [Fact]
    public void Hash_returns_lowercase_sha256_hex()
    {
        IRefreshTokenHasher hasher = new Sha256RefreshTokenHasher();

        Assert.Equal(
            "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",
            hasher.Hash("abc"));
    }

    [Fact]
    public void Hash_is_deterministic_and_differs_for_different_input()
    {
        IRefreshTokenHasher hasher = new Sha256RefreshTokenHasher();

        Assert.Equal(hasher.Hash("token-a"), hasher.Hash("token-a"));
        Assert.NotEqual(hasher.Hash("token-a"), hasher.Hash("token-b"));
    }
}
