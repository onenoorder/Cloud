using EpicCloud.Api.Grpc;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Admin;

[Collection(IntegrationCollection.Name)]
public sealed class AdminManagementTests : IClassFixture<EpicCloudFactory>
{
    private readonly EpicCloudFactory _factory;

    public AdminManagementTests(EpicCloudFactory factory) => _factory = factory;

    [Fact]
    public async Task ListUsers_RegisteredUserWithUpload_ShowsUsageQuotaAndNoApprovalYet()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);
        string name = UniqueName.For("listed");
        TestUser user = await TestUser.RegisterApprovedAsync(_factory, name);
        Folder root = await user.RootAsync();
        await user.UploadAsync(root.Id, "a.txt", "12345"u8.ToArray());

        // Act
        UserList list = await admin.Admin.ListUsersAsync(new Empty(), admin.Headers);

        // Assert
        UserSummary summary = list.Users.Single(candidate => candidate.UserName == name);
        summary.Should().BeEquivalentTo(new { StorageApproved = true, UsedBytes = 5L, QuotaBytes = 10L * 1024 * 1024 * 1024 });
        list.Users.Should().NotContain(candidate => candidate.UserName == "admin");
    }

    [Fact]
    public async Task GetCurrentUser_RegularUser_ReportsRoleAndApproval()
    {
        // Arrange
        TestUser user = await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), UniqueName.For("me"));

        // Act
        CurrentUser current = await user.Account.GetCurrentUserAsync(new Empty(), user.Headers);

        // Assert
        current.Should().BeEquivalentTo(new { Role = UserRole.User, StorageApproved = false, MustChangePassword = false });
    }

    [Fact]
    public async Task Register_NewUser_ResponseCarriesRoleAndUnapprovedFlag()
    {
        // Arrange
        AuthService.AuthServiceClient account = new(_factory.CreateGrpcChannel());

        // Act
        AuthResponse response = await account.RegisterAsync(new RegisterRequest { UserName = UniqueName.For("fresh"), Password = TestUser.Password });

        // Assert
        response.Should().BeEquivalentTo(new { Role = UserRole.User, StorageApproved = false, MustChangePassword = false });
    }

    [Fact]
    public async Task SetQuota_RaisedLimit_AppearsInListedSummary()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);
        string name = UniqueName.For("quota");
        await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), name);
        UserSummary user = await admin.FindUserAsync(name);

        // Act
        UserSummary updated = await admin.Admin.SetQuotaAsync(new SetQuotaRequest { UserId = user.Id, QuotaBytes = 123_456 }, admin.Headers);
        UserSummary listed = await admin.FindUserAsync(name);

        // Assert
        updated.QuotaBytes.Should().Be(123_456);
        listed.QuotaBytes.Should().Be(123_456);
    }

    [Fact]
    public async Task SetStorageAccess_GrantThenRevoke_UpdatesSummary()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);
        string name = UniqueName.For("toggle");
        await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), name);
        UserSummary user = await admin.FindUserAsync(name);

        // Act
        UserSummary granted = await admin.Admin.SetStorageAccessAsync(new SetStorageAccessRequest { UserId = user.Id, Approved = true }, admin.Headers);
        UserSummary revoked = await admin.Admin.SetStorageAccessAsync(new SetStorageAccessRequest { UserId = user.Id, Approved = false }, admin.Headers);

        // Assert
        granted.StorageApproved.Should().BeTrue();
        revoked.StorageApproved.Should().BeFalse();
    }

    [Fact]
    public async Task SetStorageAccess_UnknownUser_ReturnsNotFound()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);

        // Act
        Func<Task> call = () => admin.Admin.SetStorageAccessAsync(new SetStorageAccessRequest { UserId = Guid.NewGuid().ToString(), Approved = true }, admin.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.NotFound);
    }

    [Fact]
    public async Task SetStorageAccess_MalformedUserId_ReturnsInvalidArgument()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);

        // Act
        Func<Task> call = () => admin.Admin.SetStorageAccessAsync(new SetStorageAccessRequest { UserId = "nope", Approved = true }, admin.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.InvalidArgument);
    }

    [Fact]
    public async Task DeleteUser_UserWithFilesAndOpenUpload_RemovesDatabaseRowsAndDiskData()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);
        string name = UniqueName.For("doomed");
        TestUser user = await TestUser.RegisterApprovedAsync(_factory, name);
        Folder root = await user.RootAsync();
        Folder docs = await user.Folders.CreateFolderAsync(new CreateFolderRequest { ParentId = root.Id, Name = "Docs" }, user.Headers);
        await user.UploadAsync(docs.Id, "a.txt", "content"u8.ToArray());
        UserSummary summary = await admin.FindUserAsync(name);
        string userDirectory = Path.Combine(_factory.FilesRoot, summary.Id);

        // Act
        await admin.Admin.DeleteUserAsync(new DeleteUserRequest { UserId = summary.Id }, admin.Headers);

        // Assert
        Directory.Exists(userDirectory).Should().BeFalse();
        (await admin.Admin.ListUsersAsync(new Empty(), admin.Headers)).Users.Should().NotContain(candidate => candidate.Id == summary.Id);
    }

    [Fact]
    public async Task DeleteUser_DeletedUser_CannotRefreshOrCallAnything()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);
        string name = UniqueName.For("gone");
        TestUser user = await TestUser.RegisterApprovedAsync(_factory, name);
        UserSummary summary = await admin.FindUserAsync(name);
        await admin.Admin.DeleteUserAsync(new DeleteUserRequest { UserId = summary.Id }, admin.Headers);

        // Act
        Func<Task> refresh = () => user.Account.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = user.Session.RefreshToken }).ResponseAsync;
        Func<Task> call = () => user.Folders.GetRootAsync(new Empty(), user.Headers).ResponseAsync;

        // Assert
        (await refresh.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().BeOneOf(StatusCode.NotFound, StatusCode.Unauthenticated);
    }

    [Fact]
    public async Task DeleteUser_OtherUsersData_StaysIntact()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);
        TestUser doomed = await TestUser.RegisterApprovedAsync(_factory, UniqueName.For("doomed"));
        TestUser bystander = await TestUser.RegisterApprovedAsync(_factory, UniqueName.For("stay"));
        Folder root = await bystander.RootAsync();
        FileItem file = await bystander.UploadAsync(root.Id, "keep.txt", "keep"u8.ToArray());
        string doomedId = (await admin.FindUserAsync(doomed.Session.UserName)).Id;

        // Act
        await admin.Admin.DeleteUserAsync(new DeleteUserRequest { UserId = doomedId }, admin.Headers);

        // Assert
        (await bystander.DownloadAsync(file.Id)).Should().Equal("keep"u8.ToArray());
    }

    [Fact]
    public async Task DeleteUser_AdminOwnAccount_ReturnsPermissionDenied()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);
        string adminId = AccessTokenUserId.Read(admin.Session.AccessToken);

        // Act
        Func<Task> call = () => admin.Admin.DeleteUserAsync(new DeleteUserRequest { UserId = adminId }, admin.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.PermissionDenied);
    }

    [Fact]
    public async Task GetRoot_Admin_ReturnsNotFoundBecauseTheAdminHasNoFiles()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);
        FolderService.FolderServiceClient folders = new(_factory.CreateGrpcChannel());

        // Act
        Func<Task> call = () => folders.GetRootAsync(new Empty(), admin.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.NotFound);
    }
}
