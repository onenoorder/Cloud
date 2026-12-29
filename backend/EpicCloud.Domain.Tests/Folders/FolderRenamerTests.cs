using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Folders;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Folders;

public class FolderRenamerTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    [Fact]
    public async Task RenameAsync_ValidName_UpdatesDatabaseRenamesDirectoryAndCommits()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);

        // Act
        Folder result = await context.FolderRenamer.RenameAsync(context.OwnerId, docs.Id, ItemName.Create("Archive"), token);

        // Assert
        result.Name.Value.Should().Be("Archive");
        await context.Folders.Received(1).UpdateAsync(docs, token);
        await context.Storage.Received(1).RenameFolderAsync(context.MatchLocation("Docs"), "Archive", token);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task RenameAsync_RootFolder_ThrowsValidationWithoutDiskChange()
    {
        // Arrange

        // Act
        Func<Task> act = () => context.FolderRenamer.RenameAsync(context.OwnerId, context.Root.Id, ItemName.Create("Other"), token);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        await context.Storage.DidNotReceiveWithAnyArgs().RenameFolderAsync(default!, default!, default);
    }

    [Fact]
    public async Task RenameAsync_NameTaken_ThrowsConflict()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        context.Folders.IsNameTakenAsync(context.OwnerId, context.Root.Id, Arg.Any<ItemName>(), docs.Id, token).Returns(true);

        // Act
        Func<Task> act = () => context.FolderRenamer.RenameAsync(context.OwnerId, docs.Id, ItemName.Create("Archive"), token);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task RenameAsync_DiskFails_DoesNotCommit()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        context.Storage.RenameFolderAsync(Arg.Any<StorageLocation>(), Arg.Any<string>(), token).Returns(Task.FromException(new StorageException("disk")));

        // Act
        Func<Task> act = () => context.FolderRenamer.RenameAsync(context.OwnerId, docs.Id, ItemName.Create("Archive"), token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RenameAsync_CommitFails_RenamesDirectoryBack()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        context.Transaction.CommitAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new StorageException("commit")));

        // Act
        Func<Task> act = () => context.FolderRenamer.RenameAsync(context.OwnerId, docs.Id, ItemName.Create("Archive"), token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Storage.Received(1).RenameFolderAsync(context.MatchLocation("Archive"), "Docs", Arg.Any<CancellationToken>());
    }
}
