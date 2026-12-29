using EpicCloud.Api.Grpc;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Hardening;

[Collection(IntegrationCollection.Name)]
public sealed class TokenValidationTests : IClassFixture<EpicCloudFactory>
{
    private readonly EpicCloudFactory _factory;

    public TokenValidationTests(EpicCloudFactory factory) => _factory = factory;

    [Theory]
    [InlineData("garbage")]
    [InlineData("a.b")]
    [InlineData("")]
    public async Task GetRoot_InvalidToken_ReturnsUnauthenticated(string token)
    {
        // Arrange
        TestUser user = await RegisterAsync();

        // Act
        Func<Task> call = () => GetRootWithTokenAsync(user, token);

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task GetRoot_TamperedTokenPart_ReturnsUnauthenticated(int partIndex)
    {
        // Arrange
        TestUser user = await RegisterAsync();
        string tampered = Tamper(user.Session.AccessToken, partIndex);

        // Act
        Func<Task> call = () => GetRootWithTokenAsync(user, tampered);

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
    }

    [Fact]
    public async Task RefreshToken_OldTokenAfterRotation_ReturnsUnauthenticated()
    {
        // Arrange
        TestUser user = await RegisterAsync();
        string oldToken = user.Session.RefreshToken;
        await user.Account.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = oldToken });

        // Act
        Func<Task> reuse = () => user.Account.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = oldToken }).ResponseAsync;

        // Assert
        (await reuse.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
    }

    [Fact]
    public async Task RefreshToken_ValidToken_ReturnsNewRefreshTokenAndWorkingAccessToken()
    {
        // Arrange
        TestUser user = await RegisterAsync();

        // Act
        AuthResponse rotated = await user.Account.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = user.Session.RefreshToken });
        Folder root = await GetRootWithTokenAsync(user, rotated.AccessToken);

        // Assert
        rotated.RefreshToken.Should().NotBe(user.Session.RefreshToken);
        root.IsRoot.Should().BeTrue();
    }

    [Fact]
    public async Task RefreshToken_AfterLogout_ReturnsUnauthenticated()
    {
        // Arrange
        TestUser user = await RegisterAsync();
        await user.Account.LogoutAsync(new LogoutRequest { RefreshToken = user.Session.RefreshToken }, user.Headers);

        // Act
        Func<Task> call = () => user.Account.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = user.Session.RefreshToken }).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
    }

    private async Task<TestUser> RegisterAsync() =>
        await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), UniqueName.For("token"));

    private static async Task<Folder> GetRootWithTokenAsync(TestUser user, string token) =>
        await user.Folders.GetRootAsync(new Empty(), new Metadata { { "authorization", "Bearer " + token } });

    private static string Tamper(string token, int partIndex)
    {
        string[] parts = token.Split('.');
        parts[partIndex] = (parts[partIndex][0] == 'A' ? 'B' : 'A') + parts[partIndex][1..];
        return string.Join('.', parts);
    }
}
