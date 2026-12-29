using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Files;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Files;

public class FileRenamerTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    private FileRenamer Sut => new(context.Finder, context.Names, context.Locations, context.Files, context.Storage, context.Clock, context.Runner);

    [Fact]
    public async Task RenameAsync_ValidName_UpdatesDatabaseRenamesFileAndCommits()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        FileItem file = context.AddFile("a.txt", docs);

        // Act
        FileItem result = await Sut.RenameAsync(context.OwnerId, file.Id, ItemName.Create("b.txt"), token);

        // Assert
        result.Name.Value.Should().Be("b.txt");
        await context.Files.Received(1).UpdateAsync(file, token);
        await context.Storage.Received(1).RenameFileAsync(context.MatchLocation("Docs"), "a.txt", "b.txt", token);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task RenameAsync_NameTaken_ThrowsConflict()
    {
        // Arrange
        FileItem file = context.AddFile("a.txt", context.Root);
        context.Folders.IsNameTakenAsync(context.OwnerId, context.Root.Id, Arg.Any<ItemName>(), null, token).Returns(true);

        // Act
        Func<Task> act = () => Sut.RenameAsync(context.OwnerId, file.Id, ItemName.Create("b.txt"), token);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task RenameAsync_DiskFails_DoesNotCommit()
    {
        // Arrange
        FileItem file = context.AddFile("a.txt", context.Root);
        context.Storage.RenameFileAsync(Arg.Any<StorageLocation>(), Arg.Any<string>(), Arg.Any<string>(), token).Returns(Task.FromException(new StorageException("disk")));

        // Act
        Func<Task> act = () => Sut.RenameAsync(context.OwnerId, file.Id, ItemName.Create("b.txt"), token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RenameAsync_CommitFails_RenamesFileBack()
    {
        // Arrange
        FileItem file = context.AddFile("a.txt", context.Root);
        context.Transaction.CommitAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new StorageException("commit")));

        // Act
        Func<Task> act = () => Sut.RenameAsync(context.OwnerId, file.Id, ItemName.Create("b.txt"), token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Storage.Received(1).RenameFileAsync(context.MatchLocation(), "b.txt", "a.txt", Arg.Any<CancellationToken>());
    }
}
