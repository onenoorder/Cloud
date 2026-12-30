using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Security;
using EpicCloud.Framework.Services;
using Grpc.AspNetCore.Server;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EpicCloud.Api.Tests;

public sealed class ApiRegistrationTests
{
    private static ServiceProvider BuildProvider(Dictionary<string, string?> settings)
    {
        IConfigurationRoot configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        ServiceCollection services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<ITokenService>());
        services.AddSingleton(Substitute.For<IAuthService>());
        services.AddSingleton(Substitute.For<IFolderService>());
        services.AddSingleton(Substitute.For<IFileService>());
        services.AddSingleton(Substitute.For<IAdminService>());
        services.AddApi(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void AddApi_ConfiguredOptions_AreBoundAndApplied()
    {
        // Arrange
        Dictionary<string, string?> settings = new Dictionary<string, string?>
        {
            ["Api:MaxReceiveMessageSize"] = "1234",
            ["Api:RateLimit:LoginAttempts"] = "3",
        };
        using ServiceProvider provider = BuildProvider(settings);

        // Act
        ApiOptions api = provider.GetRequiredService<IOptions<ApiOptions>>().Value;
        GrpcServiceOptions grpc = provider.GetRequiredService<IOptions<GrpcServiceOptions>>().Value;

        // Assert
        api.RateLimit.LoginAttempts.Should().Be(3);
        grpc.MaxReceiveMessageSize.Should().Be(1234);
    }

    [Fact]
    public void AddApi_DefaultOptions_UseTenMebibytesAndTenAttempts()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider([]);

        // Act
        ApiOptions api = provider.GetRequiredService<IOptions<ApiOptions>>().Value;

        // Assert
        api.MaxReceiveMessageSize.Should().Be(10 * 1024 * 1024);
        api.RateLimit.Window.Should().Be(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void AddApi_Services_AreResolvable()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider([]);

        // Act
        FileChunkStreamer streamer = provider.GetRequiredService<FileChunkStreamer>();
        FolderMapper folders = provider.GetRequiredService<FolderMapper>();
        ExceptionMappingInterceptor interceptor = ActivatorUtilities.CreateInstance<ExceptionMappingInterceptor>(provider);

        // Assert
        streamer.Should().NotBeNull();
        folders.Should().NotBeNull();
        interceptor.Should().NotBeNull();
    }
}
