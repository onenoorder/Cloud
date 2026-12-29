using EpicCloud.Host.Startup;
using EpicCloud.IntegrationTests.Support;

namespace EpicCloud.IntegrationTests.Hardening;

[Collection(IntegrationCollection.Name)]
public sealed class HealthCheckCommandTests : IClassFixture<EpicCloudFactory>
{
    private readonly EpicCloudFactory _factory;

    public HealthCheckCommandTests(EpicCloudFactory factory) => _factory = factory;

    [Fact]
    public async Task Run_ReadyHost_ReturnsZero()
    {
        // Arrange
        HealthCheckCommand command = new(_factory.CreateClient());

        // Act
        int exitCode = await command.RunAsync(new Uri(_factory.Server.BaseAddress, "/health/ready"), CancellationToken.None);

        // Assert
        exitCode.Should().Be(0);
    }

    [Fact]
    public async Task Run_UnknownEndpoint_ReturnsOne()
    {
        // Arrange
        HealthCheckCommand command = new(_factory.CreateClient());

        // Act
        int exitCode = await command.RunAsync(new Uri(_factory.Server.BaseAddress, "/does-not-exist"), CancellationToken.None);

        // Assert
        exitCode.Should().Be(1);
    }

    [Fact]
    public async Task Run_UnreachableHost_ReturnsOne()
    {
        // Arrange
        using HttpClient client = new() { Timeout = TimeSpan.FromSeconds(3) };
        HealthCheckCommand command = new(client);

        // Act
        int exitCode = await command.RunAsync(new Uri("http://127.0.0.1:1/health/ready"), CancellationToken.None);

        // Assert
        exitCode.Should().Be(1);
    }

    [Theory]
    [InlineData("--healthcheck", true)]
    [InlineData("--other", false)]
    public void IsRequested_Arguments_DetectsFlag(string argument, bool expected)
    {
        // Arrange
        string[] args = [argument];

        // Act
        bool requested = HealthCheckCommand.IsRequested(args);

        // Assert
        requested.Should().Be(expected);
    }
}
