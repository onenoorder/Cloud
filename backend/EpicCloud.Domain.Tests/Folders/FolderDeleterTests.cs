using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Folders;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Folders;

public class FolderDeleterTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    [Fact]
    public async Task DeleteAsync_OwnedFolder_DeletesRecordAndDirectoryAndCommits()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);

        // Act
        await context.FolderDeleter.DeleteAsync(context.OwnerId, docs.Id, token);

        // Assert
        await context.Folders.Received(1).DeleteAsync(context.OwnerId, docs.Id, token);
        await context.Storage.Received(1).DeleteFolderAsync(context.MatchLocation("Docs"), token);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task DeleteAsync_RootFolder_ThrowsValidationWithoutChanges()
    {
        // Arrange

        // Act
        Func<Task> act = () => context.FolderDeleter.DeleteAsync(context.OwnerId, context.Root.Id, token);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        await context.Folders.DidNotReceiveWithAnyArgs().DeleteAsync(default, default, default);
    }

    [Fact]
    public async Task DeleteAsync_ForeignFolder_ThrowsNotFound()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);

        // Act
        Func<Task> act = () => context.FolderDeleter.DeleteAsync(Guid.NewGuid(), docs.Id, token);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_DiskFails_DoesNotCommit()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        context.Storage.DeleteFolderAsync(Arg.Any<StorageLocation>(), token).Returns(Task.FromException(new StorageException("disk")));

        // Act
        Func<Task> act = () => context.FolderDeleter.DeleteAsync(context.OwnerId, docs.Id, token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }
}
