using EpicCloud.Api.Grpc;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Hardening;

[Collection(IntegrationCollection.Name)]
public sealed class SecurityHeadersTests : IClassFixture<EpicCloudFactory>
{
    private readonly EpicCloudFactory _factory;

    public SecurityHeadersTests(EpicCloudFactory factory) => _factory = factory;

    [Theory]
    [InlineData("X-Content-Type-Options", "nosniff")]
    [InlineData("X-Frame-Options", "DENY")]
    [InlineData("Referrer-Policy", "no-referrer")]
    [InlineData("Cross-Origin-Opener-Policy", "same-origin")]
    [InlineData("Cache-Control", "no-store")]
    [InlineData("Content-Security-Policy", "default-src 'none'; frame-ancestors 'none'")]
    [InlineData("Permissions-Policy", "camera=()")]
    public async Task HttpResponse_Always_CarriesSecurityHeader(string header, string expected)
    {
        // Arrange
        HttpClient client = _factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync("/health");

        // Assert
        response.Headers.GetValues(header).Single().Should().Contain(expected);
    }

    [Fact]
    public async Task GrpcResponse_Always_CarriesNoStoreAndNosniff()
    {
        // Arrange
        TestUser user = await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), UniqueName.For("headers"));
        AsyncUnaryCall<Folder> call = user.Folders.GetRootAsync(new Empty(), user.Headers);

        // Act
        Metadata headers = await call.ResponseHeadersAsync;

        // Assert
        headers.GetValue("cache-control").Should().Be("no-store");
        headers.GetValue("x-content-type-options").Should().Be("nosniff");
    }

    [Fact]
    public async Task HttpResponse_PlainHttpTransport_HasNoHsts()
    {
        // Arrange
        HttpClient client = _factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync("/health");

        // Assert
        response.Headers.Contains("Strict-Transport-Security").Should().BeFalse();
    }

    [Fact]
    public async Task HttpResponse_ServerHeader_IsNotSent()
    {
        // Arrange
        HttpClient client = _factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync("/health");

        // Assert
        response.Headers.Contains("Server").Should().BeFalse();
    }
}
