using System.Net;
using EpicCloud.IntegrationTests.Support;

namespace EpicCloud.IntegrationTests.Hardening;

/// <summary>Uses its own factory because the test removes the storage root.</summary>
[Collection(IntegrationCollection.Name)]
public sealed class StorageUnavailableHealthTests : IClassFixture<EpicCloudFactory>
{
    private readonly EpicCloudFactory _factory;

    public StorageUnavailableHealthTests(EpicCloudFactory factory) => _factory = factory;

    [Fact]
    public async Task Readiness_StorageRootMissing_ReturnsServiceUnavailable()
    {
        // Arrange
        HttpClient client = _factory.CreateClient();
        Directory.CreateDirectory(_factory.FilesRoot);
        Directory.Delete(_factory.FilesRoot, true);

        // Act
        HttpResponseMessage response = await client.GetAsync("/health/ready");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Liveness_StorageRootMissing_StillReturnsOk()
    {
        // Arrange
        HttpClient client = _factory.CreateClient();
        Directory.CreateDirectory(_factory.FilesRoot);
        Directory.Delete(_factory.FilesRoot, true);

        // Act
        HttpResponseMessage response = await client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
