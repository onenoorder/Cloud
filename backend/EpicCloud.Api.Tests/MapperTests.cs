using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using System.Net;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using Grpc.Core;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Google.Protobuf;

namespace EpicCloud.Api.Tests;

public sealed class MapperTests
{
    private static readonly DateTimeOffset Moment = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);
    private readonly IdParser _ids = new();
    private readonly FileMapper _files;
    private readonly FolderMapper _folders;
    private readonly AuthMapper _auth = new();

    public MapperTests()
    {
        _files = new FileMapper(_ids);
        _folders = new FolderMapper(_ids, _files);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public void Parse_MalformedId_ThrowsValidationException(string value)
    {
        // Arrange
        IdParser parser = new IdParser();

        // Act
        Func<Guid> act = () => parser.Parse(value, "folder_id");

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void AuthMapper_ToMessage_MapsAllFields()
    {
        // Arrange
        AuthResultDto dto = new AuthResultDto("a", "r", Moment, "bob", Framework.Security.UserRole.Admin, true, true);

        // Act
        AuthResponse message = _auth.ToMessage(dto);

        // Assert
        message.AccessToken.Should().Be("a");
        message.RefreshToken.Should().Be("r");
        message.UserName.Should().Be("bob");
        message.Role.Should().Be(UserRole.Admin);
        message.StorageApproved.Should().BeTrue();
        message.MustChangePassword.Should().BeTrue();
        message.AccessTokenExpiresAt.ToDateTimeOffset().Should().Be(Moment);
    }

    [Fact]
    public void AuthMapper_ToDto_MapsRequests()
    {
        // Arrange
        LoginRequest login = new LoginRequest { UserName = "bob", Password = "pw" };

        // Act
        LoginDto dto = _auth.ToDto(login, "1.2.3.4");

        // Assert
        dto.Should().Be(new LoginDto("bob", "pw", "1.2.3.4"));
        _auth.ToDto(new RegisterRequest { UserName = "bob", Password = "pw" }).Should().Be(new RegisterDto("bob", "pw"));
        _auth.ToDto(new RefreshTokenRequest { RefreshToken = "t" }).Should().Be(new RefreshTokenDto("t"));
        _auth.ToDto(new LogoutRequest { RefreshToken = "t" }).Should().Be(new LogoutDto("t"));
        _auth.ToDto(new ChangePasswordRequest { CurrentPassword = "o", NewPassword = "n" }).Should().Be(new ChangePasswordDto("o", "n"));
    }

    [Fact]
    public void FolderMapper_ToMessage_RootWithoutParentHasEmptyParentId()
    {
        // Arrange
        FolderDto dto = new FolderDto(Guid.NewGuid(), null, "root", true);

        // Act
        Folder message = _folders.ToMessage(dto);

        // Assert
        message.ParentId.Should().BeEmpty();
        message.IsRoot.Should().BeTrue();
        message.Id.Should().Be(dto.Id.ToString());
    }

    [Fact]
    public void FolderMapper_ToMessage_ContentMapsFoldersAndFiles()
    {
        // Arrange
        FolderDto root = new FolderDto(Guid.NewGuid(), null, "root", true);
        FolderDto child = new FolderDto(Guid.NewGuid(), root.Id, "c", false);
        FileItemDto file = new FileItemDto(Guid.NewGuid(), root.Id, "f.txt", 5, "text/plain", "abc", Moment);

        // Act
        FolderContent message = _folders.ToMessage(new FolderContentDto(root, [child], [file]));

        // Assert
        message.Folders.Should().ContainSingle().Which.ParentId.Should().Be(root.Id.ToString());
        message.Files.Should().ContainSingle().Which.Sha3256.Should().Be("abc");
    }

    [Fact]
    public void FolderMapper_ToDto_ParsesIds()
    {
        // Arrange
        Guid a = Guid.NewGuid();
        Guid b = Guid.NewGuid();

        // Act
        CreateFolderDto create = _folders.ToDto(new CreateFolderRequest { ParentId = a.ToString(), Name = "n" });
        RenameFolderDto rename = _folders.ToDto(new RenameFolderRequest { FolderId = a.ToString(), NewName = "n" });
        MoveFolderDto move = _folders.ToDto(new MoveFolderRequest { FolderId = a.ToString(), NewParentId = b.ToString() });

        // Assert
        create.Should().Be(new CreateFolderDto(a, "n"));
        rename.Should().Be(new RenameFolderDto(a, "n"));
        move.Should().Be(new MoveFolderDto(a, b));
        _folders.ToFolderId(new ListFolderRequest { FolderId = a.ToString() }).Should().Be(a);
        _folders.ToFolderId(new DeleteFolderRequest { FolderId = b.ToString() }).Should().Be(b);
    }

    [Fact]
    public void FolderMapper_ToDto_MalformedParentId_ThrowsValidationException()
    {
        // Arrange
        CreateFolderRequest request = new CreateFolderRequest { ParentId = "x", Name = "n" };

        // Act
        Func<CreateFolderDto> act = () => _folders.ToDto(request);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void FileMapper_ToDto_MapsUploadRequests()
    {
        // Arrange
        Guid id = Guid.NewGuid();
        ByteString data = Google.Protobuf.ByteString.CopyFrom([1, 2, 3]);

        // Act
        StartUploadDto start = _files.ToDto(new StartUploadRequest { FolderId = id.ToString(), Name = "n", Size = 3, ContentType = "t" });
        UploadChunkDto chunk = _files.ToDto(new UploadChunkRequest { SessionId = id.ToString(), Offset = 7, Data = data });
        CompleteUploadDto complete = _files.ToDto(new CompleteUploadRequest { SessionId = id.ToString(), Sha3256 = "h" });

        // Assert
        start.Should().Be(new StartUploadDto(id, "n", 3, "t"));
        chunk.Offset.Should().Be(7);
        chunk.Data.ToArray().Should().Equal(1, 2, 3);
        complete.Should().Be(new CompleteUploadDto(id, "h"));
    }

    [Fact]
    public void FileMapper_ToDto_MapsRenameMoveAndIds()
    {
        // Arrange
        Guid a = Guid.NewGuid();
        Guid b = Guid.NewGuid();

        // Act
        RenameFileDto rename = _files.ToDto(new RenameFileRequest { FileId = a.ToString(), NewName = "n" });
        MoveFileDto move = _files.ToDto(new MoveFileRequest { FileId = a.ToString(), NewFolderId = b.ToString() });

        // Assert
        rename.Should().Be(new RenameFileDto(a, "n"));
        move.Should().Be(new MoveFileDto(a, b));
        _files.ToFileId(new DownloadRequest { FileId = a.ToString() }).Should().Be(a);
        _files.ToFileId(new DeleteFileRequest { FileId = b.ToString() }).Should().Be(b);
    }

    [Fact]
    public void FileMapper_ToMessage_MapsFileSessionAndChunkResult()
    {
        // Arrange
        Guid id = Guid.NewGuid();
        FileItemDto file = new FileItemDto(id, id, "f", 9, "t", "h", Moment);

        // Act
        FileItem fileMessage = _files.ToMessage(file);
        UploadSession session = _files.ToMessage(new UploadSessionDto(id, 8, Moment));
        UploadChunkResponse result = _files.ToMessage(new UploadChunkResultDto(42));

        // Assert
        fileMessage.ModifiedAt.ToDateTimeOffset().Should().Be(Moment);
        fileMessage.Size.Should().Be(9);
        session.ChunkSize.Should().Be(8);
        session.ExpiresAt.ToDateTimeOffset().Should().Be(Moment);
        result.ReceivedBytes.Should().Be(42);
    }

    [Fact]
    public void FileMapper_ToHeaderChunk_CarriesMetadata()
    {
        // Arrange
        FileDownloadDto dto = new FileDownloadDto("f.txt", 3, "text/plain", Stream.Null);

        // Act
        FileChunk chunk = _files.ToHeaderChunk(dto);

        // Assert
        chunk.File.Name.Should().Be("f.txt");
        chunk.File.ContentType.Should().Be("text/plain");
        chunk.File.Size.Should().Be(3);
    }

    [Fact]
    public void FileMapper_ToDataChunk_CopiesOnlyReadBytes()
    {
        // Arrange
        byte[] buffer = new byte[] { 1, 2, 3, 4 };

        // Act
        FileChunk chunk = _files.ToDataChunk(buffer, 2);

        // Assert
        chunk.Data.ToByteArray().Should().Equal(1, 2);
    }

    [Theory]
    [InlineData(Framework.Security.UserRole.User, UserRole.User)]
    [InlineData(Framework.Security.UserRole.Admin, UserRole.Admin)]
    public void AuthMapper_ToMessageCurrentUser_MapsRoleAndFlags(Framework.Security.UserRole role, UserRole expected)
    {
        // Arrange
        CurrentUserDto dto = new CurrentUserDto("bob", role, false, true);

        // Act
        CurrentUser message = _auth.ToMessage(dto);

        // Assert
        message.Should().BeEquivalentTo(new { UserName = "bob", Role = expected, StorageApproved = false, MustChangePassword = true });
    }

    [Fact]
    public void AdminMapper_ToMessageUserList_MapsEverySummary()
    {
        // Arrange
        AdminMapper mapper = new AdminMapper(_ids);
        Guid id = Guid.NewGuid();
        UserSummaryDto dto = new UserSummaryDto(id, "bob", true, 5, 10, Moment);

        // Act
        UserList message = mapper.ToMessage([dto]);

        // Assert
        UserSummary summary = message.Users.Should().ContainSingle().Subject;
        summary.Should().BeEquivalentTo(new { Id = id.ToString(), UserName = "bob", StorageApproved = true, UsedBytes = 5L, QuotaBytes = 10L });
        summary.CreatedAt.ToDateTimeOffset().Should().Be(Moment);
    }

    [Fact]
    public void AdminMapper_ToDto_ParsesUserIdAndFlag()
    {
        // Arrange
        AdminMapper mapper = new AdminMapper(_ids);
        Guid id = Guid.NewGuid();

        // Act
        SetStorageAccessDto dto = mapper.ToDto(new SetStorageAccessRequest { UserId = id.ToString(), Approved = true });
        SetQuotaDto quota = mapper.ToDto(new SetQuotaRequest { UserId = id.ToString(), QuotaBytes = 7 });
        Guid deleted = mapper.ToUserId(new DeleteUserRequest { UserId = id.ToString() });

        // Assert
        dto.Should().Be(new SetStorageAccessDto(id, true));
        quota.Should().Be(new SetQuotaDto(id, 7));
        deleted.Should().Be(id);
    }

    [Fact]
    public void AdminMapper_ToDto_MalformedUserId_ThrowsValidation()
    {
        // Arrange
        AdminMapper mapper = new AdminMapper(_ids);

        // Act
        Func<Guid> act = () => mapper.ToUserId(new DeleteUserRequest { UserId = "nope" });

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void FolderMapper_ToDtoEnsureFolderPath_ParsesParentAndKeepsSegmentOrder()
    {
        // Arrange
        Guid parent = Guid.NewGuid();
        EnsureFolderPathRequest request = new EnsureFolderPathRequest { ParentId = parent.ToString() };
        request.Segments.AddRange(["a", "b"]);

        // Act
        EnsureFolderPathDto dto = _folders.ToDto(request);

        // Assert
        dto.ParentId.Should().Be(parent);
        dto.Segments.Should().Equal("a", "b");
    }
}