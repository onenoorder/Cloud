using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Folders;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Folders;

public class FolderMoverTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    [Fact]
    public async Task MoveAsync_ValidTarget_UpdatesDatabaseMovesDirectoryAndCommits()
    {
        // Arrange
        Folder child = context.AddFolder("Child", context.AddFolder("Docs", context.Root));
        Folder pics = context.AddFolder("Pics", context.Root);

        // Act
        Folder result = await context.FolderMover.MoveAsync(context.OwnerId, child.Id, pics.Id, token);

        // Assert
        result.ParentId.Should().Be(pics.Id);
        await context.Folders.Received(1).UpdateAsync(child, token);
        await context.Storage.Received(1).MoveFolderAsync(context.MatchLocation("Docs", "Child"), context.MatchLocation("Pics"), token);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task MoveAsync_IntoOwnSubtree_ThrowsValidationWithoutDiskChange()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        Folder child = context.AddFolder("Child", docs);

        // Act
        Func<Task> act = () => context.FolderMover.MoveAsync(context.OwnerId, docs.Id, child.Id, token);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        await context.Storage.DidNotReceiveWithAnyArgs().MoveFolderAsync(default!, default!, default);
    }

    [Fact]
    public async Task MoveAsync_RootFolder_ThrowsValidation()
    {
        // Arrange
        Folder pics = context.AddFolder("Pics", context.Root);

        // Act
        Func<Task> act = () => context.FolderMover.MoveAsync(context.OwnerId, context.Root.Id, pics.Id, token);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task MoveAsync_NameTakenInTarget_ThrowsConflict()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        Folder pics = context.AddFolder("Pics", context.Root);
        context.Files.IsNameTakenAsync(context.OwnerId, pics.Id, Arg.Any<ItemName>(), null, token).Returns(true);

        // Act
        Func<Task> act = () => context.FolderMover.MoveAsync(context.OwnerId, docs.Id, pics.Id, token);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task MoveAsync_DiskFails_DoesNotCommit()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        Folder pics = context.AddFolder("Pics", context.Root);
        context.Storage.MoveFolderAsync(Arg.Any<StorageLocation>(), Arg.Any<StorageLocation>(), token).Returns(Task.FromException(new StorageException("disk")));

        // Act
        Func<Task> act = () => context.FolderMover.MoveAsync(context.OwnerId, docs.Id, pics.Id, token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MoveAsync_CommitFails_MovesDirectoryBack()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        Folder pics = context.AddFolder("Pics", context.Root);
        context.Transaction.CommitAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new StorageException("commit")));

        // Act
        Func<Task> act = () => context.FolderMover.MoveAsync(context.OwnerId, docs.Id, pics.Id, token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Storage.Received(1).MoveFolderAsync(context.MatchLocation("Pics", "Docs"), context.MatchLocation(), Arg.Any<CancellationToken>());
    }
}
