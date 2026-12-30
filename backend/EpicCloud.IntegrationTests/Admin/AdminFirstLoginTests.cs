using EpicCloud.Api.Grpc;
using EpicCloud.Api.Errors;
using EpicCloud.Framework.Exceptions;
using EpicCloud.IntegrationTests.Factories;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Admin;

/// <summary>Never changes the default password, so every test sees a freshly seeded admin.</summary>
[Collection(IntegrationCollection.Name)]
public sealed class AdminFirstLoginTests : IClassFixture<HighLoginLimitFactory>
{
    private readonly HighLoginLimitFactory _factory;

    public AdminFirstLoginTests(HighLoginLimitFactory factory) => _factory = factory;

    [Fact]
    public async Task Login_SeededAdminWithDefaultPasswordOnLocalhost_ReturnsAdminRoleAndForcesPasswordChange()
    {
        // Arrange
        AuthService.AuthServiceClient account = new(_factory.CreateGrpcChannel());

        // Act
        AuthResponse response = await AdminSession.LoginAsync(account, AdminSession.DefaultPassword);

        // Assert
        response.Should().BeEquivalentTo(new { UserName = "admin", Role = UserRole.Admin, StorageApproved = false, MustChangePassword = true });
    }

    [Fact]
    public async Task ListUsers_DefaultPasswordNotChanged_ReturnsPermissionDeniedWithPasswordChangeCode()
    {
        // Arrange
        GrpcChannelHandle admin = await GrpcChannelHandle.LoginAsync(_factory);

        // Act
        Func<Task> call = () => admin.Admin.ListUsersAsync(new Empty(), admin.Headers).ResponseAsync;

        // Assert
        RpcException error = (await call.Should().ThrowAsync<RpcException>()).Which;
        error.StatusCode.Should().Be(StatusCode.PermissionDenied);
        error.Trailers.GetValue(ExceptionStatusMapper.ErrorCodeTrailer).Should().Be(PermissionDeniedException.AdminPasswordChangeRequiredCode);
    }

    [Fact]
    public async Task GetCurrentUser_DefaultPasswordNotChanged_StillWorksAndReportsMustChangePassword()
    {
        // Arrange
        GrpcChannelHandle admin = await GrpcChannelHandle.LoginAsync(_factory);

        // Act
        CurrentUser current = await admin.Account.GetCurrentUserAsync(new Empty(), admin.Headers);

        // Assert
        current.Should().BeEquivalentTo(new { UserName = "admin", Role = UserRole.Admin, MustChangePassword = true });
    }

    [Fact]
    public async Task ChangePassword_WeakNewPassword_ReturnsInvalidArgument()
    {
        // Arrange
        GrpcChannelHandle admin = await GrpcChannelHandle.LoginAsync(_factory);

        // Act
        Func<Task> call = () => admin.Account.ChangePasswordAsync(new ChangePasswordRequest { CurrentPassword = "admin", NewPassword = "admin" }, admin.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.InvalidArgument);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_ReturnsInvalidArgument()
    {
        // Arrange
        GrpcChannelHandle admin = await GrpcChannelHandle.LoginAsync(_factory);

        // Act
        Func<Task> call = () => admin.Account.ChangePasswordAsync(new ChangePasswordRequest { CurrentPassword = "wrong", NewPassword = "Correct-Horse-Battery-9" }, admin.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.InvalidArgument);
    }

    [Fact]
    public async Task ListUsers_RegularUser_ReturnsPermissionDenied()
    {
        // Arrange
        TestUser user = await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), UniqueName.For("plain"));
        AdminService.AdminServiceClient client = new(_factory.CreateGrpcChannel());

        // Act
        Func<Task> call = () => client.ListUsersAsync(new Empty(), user.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.PermissionDenied);
    }

    [Fact]
    public async Task ListUsers_Anonymous_ReturnsUnauthenticated()
    {
        // Arrange
        AdminService.AdminServiceClient client = new(_factory.CreateGrpcChannel());

        // Act
        Func<Task> call = () => client.ListUsersAsync(new Empty()).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
    }

    private sealed class GrpcChannelHandle
    {
        private GrpcChannelHandle(Grpc.Net.Client.GrpcChannel channel, AuthResponse auth)
        {
            Account = new AuthService.AuthServiceClient(channel);
            Admin = new AdminService.AdminServiceClient(channel);
            Headers = new Metadata { { "authorization", "Bearer " + auth.AccessToken } };
        }

        public AuthService.AuthServiceClient Account { get; }

        public AdminService.AdminServiceClient Admin { get; }

        public Metadata Headers { get; }

        public static async Task<GrpcChannelHandle> LoginAsync(EpicCloudFactory factory)
        {
            Grpc.Net.Client.GrpcChannel channel = factory.CreateGrpcChannel();
            AuthResponse auth = await AdminSession.LoginAsync(new AuthService.AuthServiceClient(channel), AdminSession.DefaultPassword);
            return new GrpcChannelHandle(channel, auth);
        }
    }
}
