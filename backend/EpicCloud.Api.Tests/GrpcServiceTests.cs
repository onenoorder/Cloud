using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Services;
using Grpc.Core;
using Microsoft.Extensions.Options;

namespace EpicCloud.Api.Tests;

public sealed class GrpcServiceTests
{
    private readonly ICallerContextAccessor _callers = new CallerContextAccessor();
    private readonly IdParser _ids = new();
    private readonly Guid _id = Guid.NewGuid();
    private readonly DateTimeOffset _now = DateTimeOffset.UnixEpoch;

    [Fact]
    public async Task Login_ValidRequest_PassesClientAddressAndMapsResult()
    {
        // Arrange
        IAuthService auth = Substitute.For<IAuthService>();
        auth.LoginAsync(Arg.Any<ICallerContext>(), Arg.Any<LoginDto>(), Arg.Any<CancellationToken>()).Returns(new AuthResultDto("a", "r", _now, "bob", Framework.Security.UserRole.User, false, false));
        AuthGrpcService sut = new AuthGrpcService(auth, new AuthMapper(), _callers, new ClientAddressResolver());
        Metadata headers = new Metadata { { "x-forwarded-for", "9.9.9.9" } };

        // Act
        AuthResponse response = await sut.Login(new LoginRequest { UserName = "bob", Password = "pw" }, FakeServerCallContext.Create(headers: headers));

        // Assert
        response.AccessToken.Should().Be("a");
        await auth.Received().LoginAsync(Arg.Any<ICallerContext>(), Arg.Is<LoginDto>(d => d.ClientAddress == "9.9.9.9"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AuthService_OtherRpcs_DelegateToService()
    {
        // Arrange
        IAuthService auth = Substitute.For<IAuthService>();
        AuthResultDto result = new AuthResultDto("a", "r", _now, "bob", Framework.Security.UserRole.User, false, false);
        auth.RegisterAsync(Arg.Any<RegisterDto>(), Arg.Any<CancellationToken>()).Returns(result);
        auth.RefreshTokenAsync(Arg.Any<ICallerContext>(), Arg.Any<RefreshTokenDto>(), Arg.Any<CancellationToken>()).Returns(result);
        AuthGrpcService sut = new AuthGrpcService(auth, new AuthMapper(), _callers, new ClientAddressResolver());
        FakeServerCallContext context = FakeServerCallContext.Create();

        // Act
        AuthResponse registered = await sut.Register(new RegisterRequest(), context);
        AuthResponse refreshed = await sut.RefreshToken(new RefreshTokenRequest(), context);
        await sut.Logout(new LogoutRequest { RefreshToken = "t" }, context);
        await sut.ChangePassword(new ChangePasswordRequest { NewPassword = "n" }, context);

        // Assert
        registered.UserName.Should().Be("bob");
        refreshed.RefreshToken.Should().Be("r");
        await auth.Received().LogoutAsync(Arg.Is<LogoutDto>(d => d.RefreshToken == "t"), Arg.Any<CancellationToken>());
        await auth.Received().ChangePasswordAsync(Arg.Is<ICallerContext>(c => !c.IsAuthenticated), Arg.Is<ChangePasswordDto>(d => d.NewPassword == "n"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FolderService_Rpcs_DelegateToServiceWithCaller()
    {
        // Arrange
        IFolderService folders = Substitute.For<IFolderService>();
        FolderDto folder = new FolderDto(_id, null, "root", true);
        FolderContentDto content = new FolderContentDto(folder, [], []);
        folders.GetRootAsync(Arg.Any<ICallerContext>(), Arg.Any<CancellationToken>()).Returns(folder);
        folders.ListFolderAsync(Arg.Any<ICallerContext>(), _id, Arg.Any<CancellationToken>()).Returns(content);
        folders.CreateFolderAsync(Arg.Any<ICallerContext>(), Arg.Any<CreateFolderDto>(), Arg.Any<CancellationToken>()).Returns(folder);
        folders.RenameFolderAsync(Arg.Any<ICallerContext>(), Arg.Any<RenameFolderDto>(), Arg.Any<CancellationToken>()).Returns(folder);
        folders.MoveFolderAsync(Arg.Any<ICallerContext>(), Arg.Any<MoveFolderDto>(), Arg.Any<CancellationToken>()).Returns(folder);
        FolderGrpcService sut = new FolderGrpcService(folders, new FolderMapper(_ids, new FileMapper(_ids)), _callers);
        FakeServerCallContext context = FakeServerCallContext.Create();
        string id = _id.ToString();

        // Act
        Folder root = await sut.GetRoot(new Empty(), context);
        FolderContent listed = await sut.ListFolder(new ListFolderRequest { FolderId = id }, context);
        Folder created = await sut.CreateFolder(new CreateFolderRequest { ParentId = id, Name = "n" }, context);
        Folder renamed = await sut.RenameFolder(new RenameFolderRequest { FolderId = id, NewName = "n" }, context);
        Folder moved = await sut.MoveFolder(new MoveFolderRequest { FolderId = id, NewParentId = id }, context);
        await sut.DeleteFolder(new DeleteFolderRequest { FolderId = id }, context);

        // Assert
        new[] { root, created, renamed, moved }.Should().OnlyContain(f => f.Id == id);
        listed.Folder.Id.Should().Be(id);
        await folders.Received().DeleteFolderAsync(Arg.Any<ICallerContext>(), _id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FileService_UnaryRpcs_DelegateToService()
    {
        // Arrange
        IFileService files = Substitute.For<IFileService>();
        FileItemDto item = new FileItemDto(_id, _id, "f", 1, "t", "h", _now);
        files.StartUploadAsync(Arg.Any<ICallerContext>(), Arg.Any<StartUploadDto>(), Arg.Any<CancellationToken>()).Returns(new UploadSessionDto(_id, 8, _now));
        files.UploadChunkAsync(Arg.Any<ICallerContext>(), Arg.Any<UploadChunkDto>(), Arg.Any<CancellationToken>()).Returns(new UploadChunkResultDto(3));
        files.CompleteUploadAsync(Arg.Any<ICallerContext>(), Arg.Any<CompleteUploadDto>(), Arg.Any<CancellationToken>()).Returns(item);
        files.RenameFileAsync(Arg.Any<ICallerContext>(), Arg.Any<RenameFileDto>(), Arg.Any<CancellationToken>()).Returns(item);
        files.MoveFileAsync(Arg.Any<ICallerContext>(), Arg.Any<MoveFileDto>(), Arg.Any<CancellationToken>()).Returns(item);
        FileGrpcService sut = CreateFileService(files);
        FakeServerCallContext context = FakeServerCallContext.Create();
        string id = _id.ToString();

        // Act
        UploadSession session = await sut.StartUpload(new StartUploadRequest { FolderId = id }, context);
        UploadChunkResponse chunk = await sut.UploadChunk(new UploadChunkRequest { SessionId = id }, context);
        FileItem completed = await sut.CompleteUpload(new CompleteUploadRequest { SessionId = id }, context);
        FileItem renamed = await sut.RenameFile(new RenameFileRequest { FileId = id }, context);
        FileItem moved = await sut.MoveFile(new MoveFileRequest { FileId = id, NewFolderId = id }, context);
        await sut.DeleteFile(new DeleteFileRequest { FileId = id }, context);

        // Assert
        session.SessionId.Should().Be(id);
        chunk.ReceivedBytes.Should().Be(3);
        new[] { completed, renamed, moved }.Should().OnlyContain(f => f.Id == id);
        await files.Received().DeleteFileAsync(Arg.Any<ICallerContext>(), _id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Download_ExistingFile_StreamsChunks()
    {
        // Arrange
        IFileService files = Substitute.For<IFileService>();
        FileDownloadDto download = new FileDownloadDto("f", 3, "t", new MemoryStream([1, 2, 3]));
        files.OpenDownloadAsync(Arg.Any<ICallerContext>(), _id, Arg.Any<CancellationToken>()).Returns(download);
        FakeStreamWriter<FileChunk> writer = new FakeStreamWriter<FileChunk>();

        // Act
        await CreateFileService(files).Download(new DownloadRequest { FileId = _id.ToString() }, writer, FakeServerCallContext.Create());

        // Assert
        writer.Messages.Should().HaveCount(2);
        writer.Messages[1].Data.ToByteArray().Should().Equal(1, 2, 3);
    }

    private FileGrpcService CreateFileService(IFileService files)
    {
        FileMapper mapper = new FileMapper(_ids);
        FileChunkStreamer streamer = new FileChunkStreamer(mapper, Options.Create(new ApiOptions()));
        return new FileGrpcService(files, mapper, streamer, _callers);
    }

    [Fact]
    public async Task GetCurrentUser_AuthenticatedCaller_MapsCurrentUser()
    {
        // Arrange
        IAuthService auth = Substitute.For<IAuthService>();
        auth.GetCurrentUserAsync(Arg.Any<ICallerContext>(), Arg.Any<CancellationToken>()).Returns(new CurrentUserDto("bob", Framework.Security.UserRole.Admin, false, true));
        AuthGrpcService sut = new AuthGrpcService(auth, new AuthMapper(), _callers, new ClientAddressResolver());

        // Act
        CurrentUser result = await sut.GetCurrentUser(new Empty(), FakeServerCallContext.Create());

        // Assert
        result.Should().BeEquivalentTo(new { UserName = "bob", Role = UserRole.Admin, StorageApproved = false, MustChangePassword = true });
    }

    [Fact]
    public async Task EnsureFolderPath_ValidRequest_DelegatesAndMapsFolder()
    {
        // Arrange
        IFolderService folders = Substitute.For<IFolderService>();
        folders.EnsureFolderPathAsync(Arg.Any<ICallerContext>(), Arg.Any<EnsureFolderPathDto>(), Arg.Any<CancellationToken>()).Returns(new FolderDto(_id, Guid.NewGuid(), "Beach", false));
        FolderGrpcService sut = new FolderGrpcService(folders, new FolderMapper(_ids, new FileMapper(_ids)), _callers);
        EnsureFolderPathRequest request = new EnsureFolderPathRequest { ParentId = _id.ToString() };
        request.Segments.Add("Beach");

        // Act
        Folder result = await sut.EnsureFolderPath(request, FakeServerCallContext.Create());

        // Assert
        result.Name.Should().Be("Beach");
        await folders.Received().EnsureFolderPathAsync(Arg.Any<ICallerContext>(), Arg.Is<EnsureFolderPathDto>(d => d.ParentId == _id && d.Segments.SequenceEqual(new[] { "Beach" })), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AdminService_Rpcs_DelegateToServiceWithCaller()
    {
        // Arrange
        IAdminService admin = Substitute.For<IAdminService>();
        UserSummaryDto summary = new UserSummaryDto(_id, "bob", true, 1, 2, _now);
        admin.ListUsersAsync(Arg.Any<ICallerContext>(), Arg.Any<CancellationToken>()).Returns([summary]);
        admin.SetStorageAccessAsync(Arg.Any<ICallerContext>(), Arg.Any<SetStorageAccessDto>(), Arg.Any<CancellationToken>()).Returns(summary);
        admin.SetQuotaAsync(Arg.Any<ICallerContext>(), Arg.Any<SetQuotaDto>(), Arg.Any<CancellationToken>()).Returns(summary);
        AdminGrpcService sut = new AdminGrpcService(admin, new AdminMapper(_ids), _callers);
        FakeServerCallContext context = FakeServerCallContext.Create();
        string id = _id.ToString();

        // Act
        UserList listed = await sut.ListUsers(new Empty(), context);
        UserSummary updated = await sut.SetStorageAccess(new SetStorageAccessRequest { UserId = id, Approved = true }, context);
        await sut.SetQuota(new SetQuotaRequest { UserId = id, QuotaBytes = 9 }, context);
        await sut.DeleteUser(new DeleteUserRequest { UserId = id }, context);

        // Assert
        listed.Users.Should().ContainSingle().Which.UserName.Should().Be("bob");
        updated.Id.Should().Be(id);
        await admin.Received().SetQuotaAsync(Arg.Any<ICallerContext>(), new SetQuotaDto(_id, 9), Arg.Any<CancellationToken>());
        await admin.Received().SetStorageAccessAsync(Arg.Any<ICallerContext>(), new SetStorageAccessDto(_id, true), Arg.Any<CancellationToken>());
        await admin.Received().DeleteUserAsync(Arg.Any<ICallerContext>(), _id, Arg.Any<CancellationToken>());
    }
}