using EpicCloud.Framework.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EpicCloud.Crypto.Tests;

public sealed class AddCryptoTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void AddCrypto_WithConfiguration_ResolvesSingletonsAndAppliesOptions()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Crypto:SecretPath"] = _dir.File("none"),
            ["Crypto:KeyFilePath"] = _dir.File("master.key"),
            ["Crypto:AccessTokenLifetime"] = "00:05:00",
            ["Crypto:Argon2:MemoryKiB"] = "64",
        }).Build();
        ServiceProvider provider = new ServiceCollection().AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .AddCrypto(configuration).BuildServiceProvider();

        // Act
        AccessToken token = provider.GetRequiredService<ITokenService>().CreateAccessToken(Guid.NewGuid(), UserRole.User);

        // Assert
        token.ExpiresAt.Should().BeCloseTo(DateTimeOffset.UtcNow.AddMinutes(5), TimeSpan.FromSeconds(10));
        provider.GetRequiredService<IPasswordHasher>().Should().BeSameAs(provider.GetRequiredService<IPasswordHasher>());
        provider.GetRequiredService<IMasterKeyProvider>().GetMasterKey().Should().HaveCount(32);
    }
}
