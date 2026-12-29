using EpicCloud.IntegrationTests.Factories;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Hardening;

[Collection(IntegrationCollection.Name)]
public sealed class ExpiredTokenTests : IClassFixture<ExpiredTokenFactory>
{
    private readonly ExpiredTokenFactory _factory;

    public ExpiredTokenTests(ExpiredTokenFactory factory) => _factory = factory;

    [Fact]
    public async Task GetRoot_ExpiredAccessToken_ReturnsUnauthenticated()
    {
        // Arrange
        TestUser user = await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), UniqueName.For("expired"));

        // Act
        Func<Task> call = () => user.RootAsync();

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
    }
}
