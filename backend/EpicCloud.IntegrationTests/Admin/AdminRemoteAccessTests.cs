using EpicCloud.Api.Grpc;
using EpicCloud.IntegrationTests.Factories;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Admin;

/// <summary>The admin is reachable from localhost only; the public domain looks like a wrong password.</summary>
[Collection(IntegrationCollection.Name)]
public sealed class AdminRemoteAccessTests : IClassFixture<HighLoginLimitFactory>
{
    private const string PublicHost = "cloud.example.com";
    private readonly HighLoginLimitFactory _factory;

    public AdminRemoteAccessTests(HighLoginLimitFactory factory) => _factory = factory;

    private static Metadata Forwarded(string address) => new() { { "x-forwarded-for", address } };

    [Fact]
    public async Task Login_AdminThroughPublicHost_ReturnsGenericInvalidCredentials()
    {
        // Arrange
        AdminSession local = await AdminSession.SignInAsync(_factory);
        AuthService.AuthServiceClient remote = new(_factory.CreateGrpcChannel(PublicHost));

        // Act
        Func<Task> call = () => AdminSession.LoginAsync(remote, AdminSession.ChangedPassword);

        // Assert
        RpcException error = (await call.Should().ThrowAsync<RpcException>()).Which;
        error.StatusCode.Should().Be(StatusCode.Unauthenticated);
        error.Status.Detail.Should().Be(await WrongPasswordDetailAsync(local));
    }

    [Fact]
    public async Task Login_LocalHostHeaderButPublicForwardedFor_IsRejected()
    {
        // Arrange
        await AdminSession.SignInAsync(_factory);
        AuthService.AuthServiceClient client = new(_factory.CreateGrpcChannel());

        // Act
        Func<Task> call = () => AdminSession.LoginAsync(client, AdminSession.ChangedPassword, Forwarded("203.0.113.9"));

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
    }

    [Fact]
    public async Task Login_LocalHostHeaderWithLoopbackForwardedFor_Succeeds()
    {
        // Arrange
        await AdminSession.SignInAsync(_factory);
        AuthService.AuthServiceClient client = new(_factory.CreateGrpcChannel());

        // Act
        AuthResponse response = await AdminSession.LoginAsync(client, AdminSession.ChangedPassword, Forwarded("127.0.0.1"));

        // Assert
        response.Role.Should().Be(UserRole.Admin);
    }

    [Fact]
    public async Task Login_ManyRemoteAdminAttempts_DoNotLockTheAdminOut()
    {
        // Arrange
        AdminSession local = await AdminSession.SignInAsync(_factory);
        AuthService.AuthServiceClient remote = new(_factory.CreateGrpcChannel(PublicHost));
        foreach (int attempt in Enumerable.Range(0, 3))
        {
            Func<Task> call = () => AdminSession.LoginAsync(remote, "wrong-" + attempt);
            await call.Should().ThrowAsync<RpcException>();
        }

        // Act
        AuthResponse response = await AdminSession.LoginAsync(local.Account, AdminSession.ChangedPassword);

        // Assert
        response.Role.Should().Be(UserRole.Admin);
    }

    [Fact]
    public async Task AdminCalls_LocalAdminTokenUsedThroughPublicHost_ReturnUnauthenticated()
    {
        // Arrange
        AdminSession local = await AdminSession.SignInAsync(_factory);
        Grpc.Net.Client.GrpcChannel remote = _factory.CreateGrpcChannel(PublicHost);
        AdminService.AdminServiceClient admin = new(remote);
        AuthService.AuthServiceClient account = new(remote);

        // Act
        Func<Task> list = () => admin.ListUsersAsync(new Empty(), local.Headers).ResponseAsync;
        Func<Task> current = () => account.GetCurrentUserAsync(new Empty(), local.Headers).ResponseAsync;
        Func<Task> refresh = () => account.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = local.Session.RefreshToken }).ResponseAsync;

        // Assert
        foreach (Func<Task> call in new[] { list, current, refresh })
        {
            (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
        }
    }

    [Fact]
    public async Task Refresh_AdminRefreshTokenRejectedRemotely_StillWorksLocally()
    {
        // Arrange
        AdminSession local = await AdminSession.SignInAsync(_factory);
        AuthService.AuthServiceClient remote = new(_factory.CreateGrpcChannel(PublicHost));
        Func<Task> rejected = () => remote.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = local.Session.RefreshToken }).ResponseAsync;
        await rejected.Should().ThrowAsync<RpcException>();

        // Act
        AuthResponse refreshed = await local.Account.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = local.Session.RefreshToken });

        // Assert
        refreshed.Role.Should().Be(UserRole.Admin);
    }

    [Fact]
    public async Task Register_AdminUserName_ReturnsAlreadyExists()
    {
        // Arrange
        AuthService.AuthServiceClient client = new(_factory.CreateGrpcChannel(PublicHost));

        // Act
        Func<Task> call = () => client.RegisterAsync(new RegisterRequest { UserName = "Admin", Password = TestUser.Password }).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.AlreadyExists);
    }

    private static async Task<string> WrongPasswordDetailAsync(AdminSession local)
    {
        Func<Task> call = () => AdminSession.LoginAsync(local.Account, "definitely-wrong-password");
        return (await call.Should().ThrowAsync<RpcException>()).Which.Status.Detail;
    }
}
