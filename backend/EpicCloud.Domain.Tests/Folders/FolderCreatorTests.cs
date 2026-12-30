using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Folders;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Folders;

public class FolderCreatorTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    [Fact]
    public async Task CreateAsync_ValidParent_StoresFolderCreatesDirectoryAndCommits()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);

        // Act
        Folder result = await context.FolderCreator.CreateAsync(context.OwnerId, docs.Id, ItemName.Create("New"), token);

        // Assert
        result.ParentId.Should().Be(docs.Id);
        await context.Folders.Received(1).AddAsync(result, token);
        await context.Storage.Received(1).CreateFolderAsync(context.MatchLocation("Docs", "New"), token);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task CreateAsync_UnknownParent_ThrowsNotFound()
    {
        // Arrange

        // Act
        Func<Task> act = () => context.FolderCreator.CreateAsync(context.OwnerId, Guid.NewGuid(), ItemName.Create("New"), token);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_NameTaken_ThrowsConflictWithoutChanges()
    {
        // Arrange
        context.Files.IsNameTakenAsync(context.OwnerId, context.Root.Id, Arg.Any<ItemName>(), null, token).Returns(true);

        // Act
        Func<Task> act = () => context.FolderCreator.CreateAsync(context.OwnerId, context.Root.Id, ItemName.Create("New"), token);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        await context.Folders.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task CreateAsync_DiskFails_DoesNotCommit()
    {
        // Arrange
        context.Storage.CreateFolderAsync(Arg.Any<StorageLocation>(), token).Returns(Task.FromException(new StorageException("disk")));

        // Act
        Func<Task> act = () => context.FolderCreator.CreateAsync(context.OwnerId, context.Root.Id, ItemName.Create("New"), token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_CommitFails_RemovesCreatedDirectory()
    {
        // Arrange
        context.Transaction.CommitAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new StorageException("commit")));

        // Act
        Func<Task> act = () => context.FolderCreator.CreateAsync(context.OwnerId, context.Root.Id, ItemName.Create("New"), token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Storage.Received(1).DeleteFolderAsync(context.MatchLocation("New"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_UnapprovedUser_ThrowsPermissionDeniedWithoutChanges()
    {
        // Arrange
        context.AddUnapprovedUser();

        // Act
        Func<Task> act = () => context.FolderCreator.CreateAsync(context.OwnerId, context.Root.Id, ItemName.Create("New"), token);

        // Assert
        await act.Should().ThrowAsync<PermissionDeniedException>();
        await context.Folders.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }
}