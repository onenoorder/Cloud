using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Logging;
using EpicCloud.Services.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace EpicCloud.Services.Tests;

public sealed class ServiceCollectionExtensionsTests
{
    private static ServiceProvider BuildProvider() =>
        new ServiceCollection()
            .AddSingleton(Substitute.For<IPasswordHasher>())
            .AddSingleton(Substitute.For<ITokenService>())
            .AddSingleton<IClock>(new FixedClock())
            .AddSingleton(Substitute.For<IPasswordPolicy>())
            .AddSingleton(Substitute.For<IUserRepository>())
            .AddSingleton(Substitute.For<IFolderRepository>())
            .AddSingleton(Substitute.For<IFileRepository>())
            .AddSingleton(new DomainOptions())
            .AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>))
            .AddServices()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

    [Fact]
    public void AddServices_Always_ResolvesLoggingDecoratedServices()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider();
        using IServiceScope scope = provider.CreateScope();

        // Act
        object[] resolved = new object[]
        {
            scope.ServiceProvider.GetRequiredService<IAuthService>(),
            scope.ServiceProvider.GetRequiredService<IFolderService>(),
            scope.ServiceProvider.GetRequiredService<IFileService>(),
            scope.ServiceProvider.GetRequiredService<IAdminService>(),
        };

        // Assert
        resolved.Select(service => service.GetType()).Should()
            .Equal(typeof(LoggingAuthService), typeof(LoggingFolderService), typeof(LoggingFileService), typeof(LoggingAdminService));
    }

    [Fact]
    public async Task AddServices_ResolvedFolderService_RunsInnerImplementation()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider();
        using IServiceScope scope = provider.CreateScope();
        IFolderService service = scope.ServiceProvider.GetRequiredService<IFolderService>();

        // Act
        Func<Task<FolderDto>> act = () => service.GetRootAsync(TestCaller.Anonymous(), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>();
    }
}
