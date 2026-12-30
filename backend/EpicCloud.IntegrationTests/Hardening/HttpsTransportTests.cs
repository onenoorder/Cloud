using System.Net;
using EpicCloud.IntegrationTests.Factories;
using EpicCloud.IntegrationTests.Support;

namespace EpicCloud.IntegrationTests.Hardening;

[Collection(IntegrationCollection.Name)]
public sealed class HttpsTransportTests : IClassFixture<HttpsRequiredFactory>
{
    private readonly HttpsRequiredFactory _factory;

    public HttpsTransportTests(HttpsRequiredFactory factory) => _factory = factory;

    [Fact]
    public async Task HttpResponse_HttpsRequired_CarriesHsts()
    {
        // Arrange
        HttpClient client = _factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync("/health");

        // Assert
        response.Headers.GetValues("Strict-Transport-Security").Single().Should().Be("max-age=31536000; includeSubDomains");
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/health/ready")]
    public async Task HealthEndpoint_HttpsRequiredWithoutForwardedProto_IsReachable(string path)
    {
        // Arrange
        HttpClient client = _factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync(path);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OtherEndpoint_HttpsRequiredWithoutForwardedProto_IsRejectedWithSecurityHeaders()
    {
        // Arrange
        HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Host = "cloud.example.com";

        // Act
        HttpResponseMessage response = await client.PostAsync("/epiccloud.AuthService/Login", new ByteArrayContent([]));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Headers.GetValues("X-Content-Type-Options").Single().Should().Be("nosniff");
    }

    [Fact]
    public async Task OtherEndpoint_HttpsRequiredLocalHostWithoutForwardedProto_IsNotRejected()
    {
        // Arrange
        HttpClient client = _factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.PostAsync("/epiccloud.AuthService/Login", new ByteArrayContent([]));

        // Assert
        response.StatusCode.Should().NotBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task OtherEndpoint_HttpsRequiredLocalHostWithPublicForwardedFor_IsRejected()
    {
        // Arrange
        HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.9");

        // Act
        HttpResponseMessage response = await client.PostAsync("/epiccloud.AuthService/Login", new ByteArrayContent([]));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
