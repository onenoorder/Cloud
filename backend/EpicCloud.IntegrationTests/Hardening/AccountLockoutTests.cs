using EpicCloud.Api.Grpc;
using EpicCloud.IntegrationTests.Factories;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Hardening;

[Collection(IntegrationCollection.Name)]
public sealed class AccountLockoutTests : IClassFixture<HighLoginLimitFactory>
{
    private readonly HighLoginLimitFactory _factory;

    public AccountLockoutTests(HighLoginLimitFactory factory) => _factory = factory;

    [Fact]
    public async Task Login_CorrectPasswordAfterRepeatedBadPasswords_ReturnsUnauthenticated()
    {
        // Arrange
        (TestUser user, string name) = await RegisterAsync();
        await FailLoginAsync(user, name, 5);

        // Act
        Func<Task> call = () => user.Account.LoginAsync(new LoginRequest { UserName = name, Password = TestUser.Password }).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
    }

    [Fact]
    public async Task Login_CorrectPasswordBelowLockoutThreshold_Succeeds()
    {
        // Arrange
        (TestUser user, string name) = await RegisterAsync();
        await FailLoginAsync(user, name, 4);

        // Act
        AuthResponse response = await user.Account.LoginAsync(new LoginRequest { UserName = name, Password = TestUser.Password });

        // Assert
        response.AccessToken.Should().NotBeNullOrEmpty();
    }

    private async Task<(TestUser User, string Name)> RegisterAsync()
    {
        string name = UniqueName.For("lock");
        return (await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), name), name);
    }

    private static async Task FailLoginAsync(TestUser user, string name, int attempts)
    {
        foreach (int attempt in Enumerable.Range(0, attempts))
        {
            Func<Task> call = () => user.Account.LoginAsync(new LoginRequest { UserName = name, Password = "wrong-password-" + attempt }).ResponseAsync;
            await call.Should().ThrowAsync<RpcException>();
        }
    }
}
