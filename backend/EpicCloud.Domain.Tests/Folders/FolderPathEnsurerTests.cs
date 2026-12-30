using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Folders;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Folders;

public class FolderPathEnsurerTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    private static FolderPath PathOf(params string[] segments) => FolderPath.Create(segments, 32);

    private Task<Folder> EnsureAsync(Guid parentId, params string[] segments) =>
        context.PathEnsurer.EnsureAsync(context.OwnerId, parentId, PathOf(segments), token);

    [Fact]
    public async Task EnsureAsync_NewPath_CreatesEveryFolderOnDiskAndCommitsOnce()
    {
        // Arrange

        // Act
        Folder result = await EnsureAsync(context.Root.Id, "A", "B");

        // Assert
        result.Name.Value.Should().Be("B");
        await context.Folders.Received(2).AddAsync(Arg.Any<Folder>(), token);
        await context.Storage.Received(1).CreateFolderAsync(context.MatchLocation("A"), token);
        await context.Storage.Received(1).CreateFolderAsync(context.MatchLocation("A", "B"), token);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task EnsureAsync_NewPath_LinksEachFolderToItsParent()
    {
        // Arrange
        Folder first = null!;
        await context.Folders.AddAsync(Arg.Do<Folder>(folder => first ??= folder), token);

        // Act
        Folder result = await EnsureAsync(context.Root.Id, "A", "B");

        // Assert
        first.ParentId.Should().Be(context.Root.Id);
        result.ParentId.Should().Be(first.Id);
    }

    [Fact]
    public async Task EnsureAsync_ExistingFolderWithOtherCase_ReusesItAndKeepsItsName()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        context.Folders.FindChildAsync(context.OwnerId, context.Root.Id, Arg.Is<ItemName>(name => name.Normalized == "docs"), token).Returns(docs);

        // Act
        Folder result = await EnsureAsync(context.Root.Id, "DOCS", "New");

        // Assert
        result.ParentId.Should().Be(docs.Id);
        await context.Folders.Received(1).AddAsync(Arg.Any<Folder>(), token);
        await context.Storage.Received(1).CreateFolderAsync(context.MatchLocation("Docs", "New"), token);
    }

    [Fact]
    public async Task EnsureAsync_PathAlreadyExists_ReturnsDeepestFolderWithoutCreatingAnything()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        context.Folders.FindChildAsync(context.OwnerId, context.Root.Id, Arg.Any<ItemName>(), token).Returns(docs);

        // Act
        Folder result = await EnsureAsync(context.Root.Id, "docs");

        // Assert
        result.Should().BeSameAs(docs);
        await context.Folders.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await context.Storage.DidNotReceiveWithAnyArgs().CreateFolderAsync(default!, default);
    }

    [Fact]
    public async Task EnsureAsync_FileWithSegmentName_ThrowsConflictAndRemovesCreatedDirectories()
    {
        // Arrange
        context.Files.IsNameTakenAsync(context.OwnerId, Arg.Is<Guid>(id => id != context.Root.Id), Arg.Is<ItemName>(name => name.Value == "B"), null, token).Returns(true);

        // Act
        Func<Task<Folder>> act = () => EnsureAsync(context.Root.Id, "A", "B");

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        await context.Storage.Received(1).DeleteFolderAsync(context.MatchLocation("A"), CancellationToken.None);
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureAsync_FileWithFirstSegmentName_ThrowsConflictWithoutDiskChanges()
    {
        // Arrange
        context.Files.IsNameTakenAsync(context.OwnerId, context.Root.Id, Arg.Any<ItemName>(), null, token).Returns(true);

        // Act
        Func<Task<Folder>> act = () => EnsureAsync(context.Root.Id, "A");

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        await context.Storage.DidNotReceiveWithAnyArgs().DeleteFolderAsync(default!, default);
    }

    [Fact]
    public async Task EnsureAsync_DiskFailsOnSecondFolder_RemovesTopMostCreatedDirectoryAndDoesNotCommit()
    {
        // Arrange
        context.Storage.CreateFolderAsync(context.MatchLocation("A", "B"), token).Returns(Task.FromException(new StorageException("disk")));

        // Act
        Func<Task<Folder>> act = () => EnsureAsync(context.Root.Id, "A", "B");

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Storage.Received(1).DeleteFolderAsync(context.MatchLocation("A"), CancellationToken.None);
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureAsync_CleanupFails_ReportsOriginalError()
    {
        // Arrange
        context.Storage.CreateFolderAsync(context.MatchLocation("A", "B"), token).Returns(Task.FromException(new ConflictException("exists")));
        context.Storage.DeleteFolderAsync(Arg.Any<StorageLocation>(), Arg.Any<CancellationToken>()).Returns(Task.FromException(new StorageException("cleanup")));

        // Act
        Func<Task<Folder>> act = () => EnsureAsync(context.Root.Id, "A", "B");

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task EnsureAsync_CommitFails_RemovesCreatedDirectories()
    {
        // Arrange
        context.Transaction.CommitAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new StorageException("commit")));

        // Act
        Func<Task<Folder>> act = () => EnsureAsync(context.Root.Id, "A", "B");

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Storage.Received(1).DeleteFolderAsync(context.MatchLocation("A"), CancellationToken.None);
    }

    [Fact]
    public async Task EnsureAsync_CommitFailsAfterReusingExistingPath_LeavesDiskUntouched()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        context.Folders.FindChildAsync(context.OwnerId, context.Root.Id, Arg.Any<ItemName>(), token).Returns(docs);
        context.Transaction.CommitAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new StorageException("commit")));

        // Act
        Func<Task<Folder>> act = () => EnsureAsync(context.Root.Id, "Docs");

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Storage.DidNotReceiveWithAnyArgs().DeleteFolderAsync(default!, default);
    }

    [Fact]
    public async Task EnsureAsync_UnapprovedUser_ThrowsPermissionDeniedWithoutChanges()
    {
        // Arrange
        context.AddUnapprovedUser();

        // Act
        Func<Task<Folder>> act = () => EnsureAsync(context.Root.Id, "A");

        // Assert
        (await act.Should().ThrowAsync<PermissionDeniedException>()).Which.ErrorCode.Should().Be(PermissionDeniedException.StorageNotApprovedCode);
        await context.Folders.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task EnsureAsync_ForeignOrUnknownParent_ThrowsNotFoundWithoutChanges()
    {
        // Arrange

        // Act
        Func<Task<Folder>> act = () => EnsureAsync(Guid.NewGuid(), "A");

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
        await context.Folders.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task EnsureAsync_PathBeyondMaximumDepth_ThrowsValidationWithoutChanges()
    {
        // Arrange
        context.Options = new DomainOptions { MaxFolderDepth = 2 };
        Folder docs = context.AddFolder("Docs", context.Root);

        // Act
        Func<Task<Folder>> act = () => EnsureAsync(docs.Id, "A", "B");

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        await context.Folders.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }
}
