using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Security;
using Microsoft.Extensions.DependencyInjection;

namespace EpicCloud.Domain.Tests;

public class DomainServiceCollectionExtensionsTests
{
    [Theory]
    [InlineData(typeof(IUserRepository))]
    [InlineData(typeof(IFolderRepository))]
    [InlineData(typeof(IFileRepository))]
    [InlineData(typeof(IPasswordPolicy))]
    public void AddDomain_GatewaysRegistered_ResolvesPublicServices(Type serviceType)
    {
        // Arrange
        IServiceCollection services = WithGateways(new ServiceCollection()).AddDomain();
        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using IServiceScope scope = provider.CreateScope();

        // Act
        object? result = scope.ServiceProvider.GetService(serviceType);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void AddDomain_NoOptionsRegistered_RegistersDefaultOptions()
    {
        // Arrange
        IServiceCollection services = WithGateways(new ServiceCollection()).AddDomain();
        using ServiceProvider provider = services.BuildServiceProvider();

        // Act
        DomainOptions result = provider.GetRequiredService<DomainOptions>();

        // Assert
        result.Should().Be(new DomainOptions());
    }

    [Fact]
    public void AddDomain_OptionsAlreadyRegistered_KeepsHostOptions()
    {
        // Arrange
        DomainOptions hostOptions = new DomainOptions { DefaultQuotaBytes = 5 };
        IServiceCollection services = WithGateways(new ServiceCollection()).AddSingleton(hostOptions).AddDomain();
        using ServiceProvider provider = services.BuildServiceProvider();

        // Act
        DomainOptions result = provider.GetRequiredService<DomainOptions>();

        // Assert
        result.Should().BeSameAs(hostOptions);
    }

    private static IServiceCollection WithGateways(IServiceCollection services) =>
        services
            .AddSingleton(Substitute.For<IUserGateway>())
            .AddSingleton(Substitute.For<IRefreshTokenGateway>())
            .AddSingleton(Substitute.For<IFolderGateway>())
            .AddSingleton(Substitute.For<IFileGateway>())
            .AddSingleton(Substitute.For<ISessionGateway>())
            .AddSingleton(Substitute.For<ITransactionGateway>())
            .AddSingleton(Substitute.For<IFileStorageGateway>())
            .AddSingleton(Substitute.For<IClock>());
}
