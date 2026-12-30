using EpicCloud.Api.Errors;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Exceptions;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Admin;

[Collection(IntegrationCollection.Name)]
public sealed class StorageApprovalTests : IClassFixture<EpicCloudFactory>
{
    private readonly EpicCloudFactory _factory;

    public StorageApprovalTests(EpicCloudFactory factory) => _factory = factory;

    private static async Task AssertNotApprovedAsync(Func<Task> call)
    {
        RpcException error = (await call.Should().ThrowAsync<RpcException>()).Which;
        error.StatusCode.Should().Be(StatusCode.PermissionDenied);
        error.Trailers.GetValue(ExceptionStatusMapper.ErrorCodeTrailer).Should().Be(PermissionDeniedException.StorageNotApprovedCode);
    }

    [Fact]
    public async Task WriteCalls_UnapprovedUser_ReturnPermissionDeniedWithApprovalCode()
    {
        // Arrange
        TestUser user = await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), UniqueName.For("waiting"));
        Folder root = await user.RootAsync();
        Func<Task> startUpload = () => user.Files.StartUploadAsync(new StartUploadRequest { FolderId = root.Id, Name = "a.txt", Size = 1, ContentType = "text/plain" }, user.Headers).ResponseAsync;
        Func<Task> createFolder = () => user.Folders.CreateFolderAsync(new CreateFolderRequest { ParentId = root.Id, Name = "Docs" }, user.Headers).ResponseAsync;
        Func<Task> ensurePath = () => user.Folders.EnsureFolderPathAsync(NewPathRequest(root.Id, "Docs"), user.Headers).ResponseAsync;

        // Act & Assert
        await AssertNotApprovedAsync(startUpload);
        await AssertNotApprovedAsync(createFolder);
        await AssertNotApprovedAsync(ensurePath);
    }

    [Fact]
    public async Task ReadCalls_UnapprovedUser_StillWork()
    {
        // Arrange
        TestUser user = await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), UniqueName.For("reader"));
        Folder root = await user.RootAsync();

        // Act
        FolderContent content = await user.Folders.ListFolderAsync(new ListFolderRequest { FolderId = root.Id }, user.Headers);

        // Assert
        content.Folders.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateFolderAndUpload_UserApprovedAfterwards_Succeed()
    {
        // Arrange
        string name = UniqueName.For("approved");
        TestUser user = await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), name);
        Folder root = await user.RootAsync();
        Func<Task> denied = () => user.Folders.CreateFolderAsync(new CreateFolderRequest { ParentId = root.Id, Name = "Docs" }, user.Headers).ResponseAsync;
        await denied.Should().ThrowAsync<RpcException>();
        AdminSession admin = await AdminSession.SignInAsync(_factory);

        // Act
        await admin.SetStorageAccessAsync(name, true);
        Folder docs = await user.Folders.CreateFolderAsync(new CreateFolderRequest { ParentId = root.Id, Name = "Docs" }, user.Headers);
        FileItem file = await user.UploadAsync(docs.Id, "a.txt", "hi"u8.ToArray());

        // Assert
        (await user.DownloadAsync(file.Id)).Should().Equal("hi"u8.ToArray());
    }

    [Fact]
    public async Task SetStorageAccess_RevokeWithOpenUpload_RemovesSessionPartFileAndKeepsExistingFiles()
    {
        // Arrange
        string name = UniqueName.For("revoked");
        TestUser user = await TestUser.RegisterApprovedAsync(_factory, name);
        Folder root = await user.RootAsync();
        FileItem existing = await user.UploadAsync(root.Id, "keep.txt", "keep"u8.ToArray());
        UploadSession session = await user.Files.StartUploadAsync(new StartUploadRequest { FolderId = root.Id, Name = "open.txt", Size = 10, ContentType = "text/plain" }, user.Headers);
        await user.Files.UploadChunkAsync(new UploadChunkRequest { SessionId = session.SessionId, Offset = 0, Data = Google.Protobuf.ByteString.CopyFrom("12345"u8.ToArray()) }, user.Headers);
        string partFile = Path.Combine(_factory.FilesRoot, ".uploads", session.SessionId + ".part");
        File.Exists(partFile).Should().BeTrue();
        AdminSession admin = await AdminSession.SignInAsync(_factory);

        // Act
        await admin.SetStorageAccessAsync(name, false);

        // Assert
        File.Exists(partFile).Should().BeFalse();
        (await user.DownloadAsync(existing.Id)).Should().Equal("keep"u8.ToArray());
        Func<Task> resume = () => user.Files.UploadChunkAsync(new UploadChunkRequest { SessionId = session.SessionId, Offset = 5, Data = Google.Protobuf.ByteString.CopyFrom("67890"u8.ToArray()) }, user.Headers).ResponseAsync;
        await AssertNotApprovedAsync(resume);
    }

    [Fact]
    public async Task CompleteUpload_RevokedBeforeCompletion_ReturnsPermissionDenied()
    {
        // Arrange
        string name = UniqueName.For("late");
        TestUser user = await TestUser.RegisterApprovedAsync(_factory, name);
        Folder root = await user.RootAsync();
        UploadSession session = await user.Files.StartUploadAsync(new StartUploadRequest { FolderId = root.Id, Name = "late.txt", Size = 2, ContentType = "text/plain" }, user.Headers);
        await user.Files.UploadChunkAsync(new UploadChunkRequest { SessionId = session.SessionId, Offset = 0, Data = Google.Protobuf.ByteString.CopyFrom("hi"u8.ToArray()) }, user.Headers);
        AdminSession admin = await AdminSession.SignInAsync(_factory);
        await admin.SetStorageAccessAsync(name, false);

        // Act
        Func<Task> complete = () => user.Files.CompleteUploadAsync(new CompleteUploadRequest { SessionId = session.SessionId, Sha3256 = TestUser.Sha3("hi"u8.ToArray()) }, user.Headers).ResponseAsync;

        // Assert
        await AssertNotApprovedAsync(complete);
    }

    private static EnsureFolderPathRequest NewPathRequest(string parentId, params string[] segments)
    {
        EnsureFolderPathRequest request = new() { ParentId = parentId };
        request.Segments.AddRange(segments);
        return request;
    }
}
