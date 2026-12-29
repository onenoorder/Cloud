using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Files;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Files;

public class FileMoverTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    private FileMover Sut => new(context.Finder, context.Names, context.Locations, context.Files, context.Storage, context.Clock, context.Runner);

    [Fact]
    public async Task MoveAsync_ValidTarget_UpdatesDatabaseMovesFileAndCommits()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        FileItem file = context.AddFile("a.txt", context.Root);

        // Act
        FileItem result = await Sut.MoveAsync(context.OwnerId, file.Id, docs.Id, token);

        // Assert
        result.FolderId.Should().Be(docs.Id);
        await context.Files.Received(1).UpdateAsync(file, token);
        await context.Storage.Received(1).MoveFileAsync(context.MatchLocation(), "a.txt", context.MatchLocation("Docs"), token);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task MoveAsync_UnknownTargetFolder_ThrowsNotFound()
    {
        // Arrange
        FileItem file = context.AddFile("a.txt", context.Root);

        // Act
        Func<Task> act = () => Sut.MoveAsync(context.OwnerId, file.Id, Guid.NewGuid(), token);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task MoveAsync_NameTakenInTarget_ThrowsConflict()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        FileItem file = context.AddFile("a.txt", context.Root);
        context.Folders.IsNameTakenAsync(context.OwnerId, docs.Id, Arg.Any<ItemName>(), null, token).Returns(true);

        // Act
        Func<Task> act = () => Sut.MoveAsync(context.OwnerId, file.Id, docs.Id, token);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task MoveAsync_DiskFails_DoesNotCommit()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        FileItem file = context.AddFile("a.txt", context.Root);
        context.Storage.MoveFileAsync(Arg.Any<StorageLocation>(), Arg.Any<string>(), Arg.Any<StorageLocation>(), token).Returns(Task.FromException(new StorageException("disk")));

        // Act
        Func<Task> act = () => Sut.MoveAsync(context.OwnerId, file.Id, docs.Id, token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MoveAsync_CommitFails_MovesFileBack()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        FileItem file = context.AddFile("a.txt", context.Root);
        context.Transaction.CommitAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new StorageException("commit")));

        // Act
        Func<Task> act = () => Sut.MoveAsync(context.OwnerId, file.Id, docs.Id, token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Storage.Received(1).MoveFileAsync(context.MatchLocation("Docs"), "a.txt", context.MatchLocation(), Arg.Any<CancellationToken>());
    }
}
