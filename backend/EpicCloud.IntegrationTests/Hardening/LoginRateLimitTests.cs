using EpicCloud.Api.Grpc;
using EpicCloud.IntegrationTests.Factories;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Hardening;

[Collection(IntegrationCollection.Name)]
public sealed class LoginRateLimitTests : IClassFixture<LowLoginLimitFactory>
{
    private readonly LowLoginLimitFactory _factory;

    public LoginRateLimitTests(LowLoginLimitFactory factory) => _factory = factory;

    [Fact]
    public async Task Login_MoreAttemptsThanConfigured_ReturnsResourceExhausted()
    {
        // Arrange
        string name = UniqueName.For("rate");
        TestUser user = await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), name);
        LoginRequest request = new() { UserName = name, Password = TestUser.Password };
        await user.Account.LoginAsync(request);
        await user.Account.LoginAsync(request);
        await user.Account.LoginAsync(request);

        // Act
        Func<Task> fourth = () => user.Account.LoginAsync(request).ResponseAsync;

        // Assert
        (await fourth.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.ResourceExhausted);
    }
}
