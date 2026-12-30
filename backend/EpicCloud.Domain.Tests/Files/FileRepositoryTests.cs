using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Files;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Files;

public class FileRepositoryTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    private FileRepository Sut => new(
        new UploadStarter(context.Approval, context.Finder, context.Names, context.Quota, context.Sessions, context.Clock, context.Options),
        new ChunkAppender(context.Approval, context.Finder, context.ExpiryGuard, context.Storage, context.Sessions),
        new UploadCompleter(context.Approval, context.Finder, context.ExpiryGuard, context.Verifier, context.Names, context.Committer),
        new FileDownloader(context.Finder, context.Locations, context.Storage),
        new FileRenamer(context.Finder, context.Names, context.Locations, context.Files, context.Storage, context.Clock, context.Runner),
        new FileMover(context.Finder, context.Names, context.Locations, context.Files, context.Storage, context.Clock, context.Runner),
        new FileDeleter(context.Finder, context.Locations, context.Files, context.Storage, context.Runner));

    [Fact]
    public async Task StartUploadAsync_ValidRequest_ReturnsSession()
    {
        // Arrange
        context.AddUser(100);

        // Act
        UploadSession result = await Sut.StartUploadAsync(context.OwnerId, context.Root.Id, ItemName.Create("a.bin"), FileSize.Create(3), "text/plain", token);

        // Assert
        result.ExpectedSize.Bytes.Should().Be(3);
    }

    [Fact]
    public async Task AppendChunkAsync_ValidChunk_ReturnsUpdatedSession()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b, context.Root);

        // Act
        UploadSession result = await Sut.AppendChunkAsync(context.OwnerId, session.Id, 0, new byte[] { 1 }, token);

        // Assert
        result.ReceivedBytes.Should().Be(1);
    }

    [Fact]
    public async Task CompleteUploadAsync_ValidUpload_ReturnsFile()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b.Complete(), context.Root);
        context.Storage.ComputeUploadHashAsync(session.Id, token).Returns(TestHashes.Valid.Hex);

        // Act
        FileItem result = await Sut.CompleteUploadAsync(context.OwnerId, session.Id, TestHashes.Valid, token);

        // Assert
        result.Name.Value.Should().Be("upload.bin");
    }

    [Fact]
    public async Task OpenDownloadAsync_OwnedFile_ReturnsDownload()
    {
        // Arrange
        FileItem file = context.AddFile("a.txt", context.Root);
        using MemoryStream content = new MemoryStream();
        context.Storage.OpenReadAsync(Arg.Any<StorageLocation>(), "a.txt", token).Returns(content);

        // Act
        FileDownload result = await Sut.OpenDownloadAsync(context.OwnerId, file.Id, token);

        // Assert
        result.Content.Should().BeSameAs(content);
    }

    [Fact]
    public async Task RenameAsync_ValidName_ReturnsRenamedFile()
    {
        // Arrange
        FileItem file = context.AddFile("a.txt", context.Root);

        // Act
        FileItem result = await Sut.RenameAsync(context.OwnerId, file.Id, ItemName.Create("b.txt"), token);

        // Assert
        result.Name.Value.Should().Be("b.txt");
    }

    [Fact]
    public async Task MoveAsync_ValidTarget_ReturnsMovedFile()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        FileItem file = context.AddFile("a.txt", context.Root);

        // Act
        FileItem result = await Sut.MoveAsync(context.OwnerId, file.Id, docs.Id, token);

        // Assert
        result.FolderId.Should().Be(docs.Id);
    }

    [Fact]
    public async Task DeleteAsync_OwnedFile_DeletesRecord()
    {
        // Arrange
        FileItem file = context.AddFile("a.txt", context.Root);

        // Act
        await Sut.DeleteAsync(context.OwnerId, file.Id, token);

        // Assert
        await context.Files.Received(1).DeleteAsync(context.OwnerId, file.Id, token);
    }
}
