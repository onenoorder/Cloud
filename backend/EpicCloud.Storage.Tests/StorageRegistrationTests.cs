using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EpicCloud.Storage.Tests;

public sealed class StorageRegistrationTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "epiccloud-di-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }

    [Fact]
    public void AddStorage_WithConfiguration_ResolvesGatewayWithConfiguredRoot()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider();

        // Act
        IFileStorageGateway gateway = provider.GetRequiredService<IFileStorageGateway>();
        SafePathResolver paths = provider.GetRequiredService<SafePathResolver>();

        // Assert
        gateway.Should().BeOfType<FileStorageGateway>();
        paths.RootPath.Should().Be(Path.GetFullPath(_root));
    }

    [Fact]
    public async Task StartAsync_Hosted_CreatesRootAndUploadsDirectory()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider();
        IHostedService initializer = provider.GetServices<IHostedService>().Single();

        // Act
        await initializer.StartAsync(default);

        // Assert
        Directory.Exists(Path.Combine(_root, ".uploads")).Should().BeTrue();
    }

    [Fact]
    public async Task StopAsync_Hosted_Completes()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider();
        IHostedService initializer = provider.GetServices<IHostedService>().Single();

        // Act
        Func<Task> act = () => initializer.StopAsync(default);

        // Assert
        await act.Should().NotThrowAsync();
    }

    private ServiceProvider BuildProvider()
    {
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:RootPath"] = _root })
            .Build();
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton<IContentHasher, Sha3TestHasher>();
        services.AddStorage(configuration);
        return services.BuildServiceProvider();
    }
}
