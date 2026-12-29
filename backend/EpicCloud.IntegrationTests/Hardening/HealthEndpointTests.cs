using System.Net;
using EpicCloud.IntegrationTests.Support;

namespace EpicCloud.IntegrationTests.Hardening;

[Collection(IntegrationCollection.Name)]
public sealed class HealthEndpointTests : IClassFixture<EpicCloudFactory>
{
    private readonly EpicCloudFactory _factory;

    public HealthEndpointTests(EpicCloudFactory factory) => _factory = factory;

    [Theory]
    [InlineData("/health")]
    [InlineData("/health/ready")]
    public async Task HealthEndpoint_RunningHost_ReturnsHealthy(string path)
    {
        // Arrange
        HttpClient client = _factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync(path);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be("Healthy");
    }
}
