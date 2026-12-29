using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Files;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Files;

public sealed class FileServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly IFileRepository files = Substitute.For<IFileRepository>();
    private readonly FileService sut;
    private readonly TestCaller caller = TestCaller.Authenticated();

    public FileServiceTests() => sut = new FileService(files, new DomainOptions { ChunkSizeBytes = 1024 });

    public static TheoryData<Func<IFileService, ICallerContext, Task>> AllUseCases => new()
    {
        (s, c) => s.StartUploadAsync(c, new StartUploadDto(Guid.NewGuid(), "a.txt", 1, "text/plain"), Ct),
        (s, c) => s.UploadChunkAsync(c, new UploadChunkDto(Guid.NewGuid(), 0, new byte[] { 1 }), Ct),
        (s, c) => s.CompleteUploadAsync(c, new CompleteUploadDto(Guid.NewGuid(), EntityBuilder.HashHex), Ct),
        (s, c) => s.OpenDownloadAsync(c, Guid.NewGuid(), Ct),
        (s, c) => s.RenameFileAsync(c, new RenameFileDto(Guid.NewGuid(), "b.txt"), Ct),
        (s, c) => s.MoveFileAsync(c, new MoveFileDto(Guid.NewGuid(), Guid.NewGuid()), Ct),
        (s, c) => s.DeleteFileAsync(c, Guid.NewGuid(), Ct),
    };

    [Theory]
    [MemberData(nameof(AllUseCases))]
    public async Task UseCase_AnonymousCaller_ThrowsUnauthenticatedWithoutTouchingRepository(Func<IFileService, ICallerContext, Task> useCase)
    {
        // Arrange
        TestCaller anonymous = TestCaller.Anonymous();

        // Act
        Func<Task> act = () => useCase(sut, anonymous);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>();
        files.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task StartUploadAsync_ValidRequest_ReturnsSessionWithConfiguredChunkSize()
    {
        // Arrange
        UploadSession session = EntityBuilder.Session();
        Guid folderId = Guid.NewGuid();
        files.StartUploadAsync(caller.UserId, folderId, ItemName.Create("a.txt"), FileSize.Create(100), "text/plain", Ct).Returns(session);

        // Act
        UploadSessionDto result = await sut.StartUploadAsync(caller, new StartUploadDto(folderId, "a.txt", 100, "text/plain"), Ct);

        // Assert
        result.Should().Be(new UploadSessionDto(session.Id, 1024, session.ExpiresAt));
    }

    [Theory]
    [InlineData("a/b.txt", 10)]
    [InlineData("a.txt", -1)]
    public async Task StartUploadAsync_InvalidNameOrSize_ThrowsValidation(string name, long size)
    {
        // Arrange
        StartUploadDto request = new StartUploadDto(Guid.NewGuid(), name, size, "text/plain");

        // Act
        Func<Task<UploadSessionDto>> act = () => sut.StartUploadAsync(caller, request, Ct);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task UploadChunkAsync_ValidChunk_ReturnsReceivedBytes()
    {
        // Arrange
        UploadSession session = EntityBuilder.Session(received: 7);
        byte[] data = new byte[] { 1, 2, 3 };
        files.AppendChunkAsync(caller.UserId, session.Id, 4, Arg.Any<ReadOnlyMemory<byte>>(), Ct).Returns(session);

        // Act
        UploadChunkResultDto result = await sut.UploadChunkAsync(caller, new UploadChunkDto(session.Id, 4, data), Ct);

        // Assert
        result.Should().Be(new UploadChunkResultDto(7));
    }

    [Fact]
    public async Task CompleteUploadAsync_ValidHash_ReturnsFileWithHexHash()
    {
        // Arrange
        FileItem file = EntityBuilder.File();
        Guid sessionId = Guid.NewGuid();
        files.CompleteUploadAsync(caller.UserId, sessionId, ContentHash.FromHex(EntityBuilder.HashHex), Ct).Returns(file);

        // Act
        FileItemDto result = await sut.CompleteUploadAsync(caller, new CompleteUploadDto(sessionId, EntityBuilder.HashHex), Ct);

        // Assert
        result.Should().Be(new FileItemDto(file.Id, file.FolderId, "a.txt", 42, "text/plain", EntityBuilder.HashHex, FixedClock.Default));
    }

    [Fact]
    public async Task CompleteUploadAsync_MalformedHash_ThrowsValidation()
    {
        // Arrange
        CompleteUploadDto request = new CompleteUploadDto(Guid.NewGuid(), "xyz");

        // Act
        Func<Task<FileItemDto>> act = () => sut.CompleteUploadAsync(caller, request, Ct);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task OpenDownloadAsync_ExistingFile_ReturnsMetadataAndStream()
    {
        // Arrange
        FileItem file = EntityBuilder.File();
        using MemoryStream stream = new MemoryStream();
        files.OpenDownloadAsync(caller.UserId, file.Id, Ct).Returns(new FileDownload(file, stream));

        // Act
        FileDownloadDto result = await sut.OpenDownloadAsync(caller, file.Id, Ct);

        // Assert
        result.Should().Be(new FileDownloadDto("a.txt", 42, "text/plain", stream));
    }

    [Fact]
    public async Task RenameFileAsync_ValidName_RenamesForCaller()
    {
        // Arrange
        FileItem file = EntityBuilder.File();
        files.RenameAsync(caller.UserId, file.Id, ItemName.Create("b.txt"), Ct).Returns(file);

        // Act
        FileItemDto result = await sut.RenameFileAsync(caller, new RenameFileDto(file.Id, "b.txt"), Ct);

        // Assert
        result.Id.Should().Be(file.Id);
    }

    [Fact]
    public async Task MoveFileAsync_ValidRequest_MovesForCaller()
    {
        // Arrange
        FileItem file = EntityBuilder.File();
        Guid target = Guid.NewGuid();
        files.MoveAsync(caller.UserId, file.Id, target, Ct).Returns(file);

        // Act
        FileItemDto result = await sut.MoveFileAsync(caller, new MoveFileDto(file.Id, target), Ct);

        // Assert
        result.FolderId.Should().Be(file.FolderId);
    }

    [Fact]
    public async Task DeleteFileAsync_AuthenticatedCaller_DeletesForCaller()
    {
        // Arrange
        Guid fileId = Guid.NewGuid();

        // Act
        await sut.DeleteFileAsync(caller, fileId, Ct);

        // Assert
        await files.Received(1).DeleteAsync(caller.UserId, fileId, Ct);
    }
}
