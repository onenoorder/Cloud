using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Files;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Files;

public class FileDeleterTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    private FileDeleter Sut => new(context.Finder, context.Locations, context.Files, context.Storage, context.Runner);

    [Fact]
    public async Task DeleteAsync_OwnedFile_DeletesRecordAndFileAndCommits()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        FileItem file = context.AddFile("a.txt", docs);

        // Act
        await Sut.DeleteAsync(context.OwnerId, file.Id, token);

        // Assert
        await context.Files.Received(1).DeleteAsync(context.OwnerId, file.Id, token);
        await context.Storage.Received(1).DeleteFileAsync(context.MatchLocation("Docs"), "a.txt", token);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task DeleteAsync_MissingFile_ThrowsNotFound()
    {
        // Arrange

        // Act
        Func<Task> act = () => Sut.DeleteAsync(context.OwnerId, Guid.NewGuid(), token);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_DiskFails_DoesNotCommit()
    {
        // Arrange
        FileItem file = context.AddFile("a.txt", context.Root);
        context.Storage.DeleteFileAsync(Arg.Any<StorageLocation>(), Arg.Any<string>(), token).Returns(Task.FromException(new StorageException("disk")));

        // Act
        Func<Task> act = () => Sut.DeleteAsync(context.OwnerId, file.Id, token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }
}
