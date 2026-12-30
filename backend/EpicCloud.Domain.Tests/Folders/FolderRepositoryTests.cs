using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Folders;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Folders;

public class FolderRepositoryTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    private FolderRepository Sut => new(
        context.Finder, context.Folders, context.Files, context.FolderCreator, context.FolderRenamer, context.FolderMover, context.FolderDeleter, context.PathEnsurer);

    [Fact]
    public async Task GetRootAsync_ExistingUser_ReturnsRootFolder()
    {
        // Arrange
        context.AddUser(100);

        // Act
        Folder result = await Sut.GetRootAsync(context.OwnerId, token);

        // Assert
        result.Should().BeSameAs(context.Root);
    }

    [Fact]
    public async Task ListAsync_OwnedFolder_ReturnsFolderWithChildrenAndFiles()
    {
        // Arrange
        Folder child = context.AddFolder("Docs", context.Root);
        FileItem file = context.AddFile("a.txt", context.Root);
        context.Folders.ListChildrenAsync(context.OwnerId, context.Root.Id, token).Returns([child]);
        context.Files.ListByFolderAsync(context.OwnerId, context.Root.Id, token).Returns([file]);

        // Act
        FolderContent result = await Sut.ListAsync(context.OwnerId, context.Root.Id, token);

        // Assert
        result.Should().BeEquivalentTo(new { Folder = context.Root, Folders = new[] { child }, Files = new[] { file } });
    }

    [Fact]
    public async Task ListAsync_ForeignFolder_ThrowsNotFound()
    {
        // Arrange

        // Act
        Func<Task> act = () => Sut.ListAsync(Guid.NewGuid(), context.Root.Id, token);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_ValidInput_ReturnsNewFolder()
    {
        // Arrange

        // Act
        Folder result = await Sut.CreateAsync(context.OwnerId, context.Root.Id, ItemName.Create("New"), token);

        // Assert
        result.Name.Value.Should().Be("New");
    }

    [Fact]
    public async Task RenameAsync_ValidInput_ReturnsRenamedFolder()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);

        // Act
        Folder result = await Sut.RenameAsync(context.OwnerId, docs.Id, ItemName.Create("Archive"), token);

        // Assert
        result.Name.Value.Should().Be("Archive");
    }

    [Fact]
    public async Task MoveAsync_ValidInput_ReturnsMovedFolder()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        Folder pics = context.AddFolder("Pics", context.Root);

        // Act
        Folder result = await Sut.MoveAsync(context.OwnerId, docs.Id, pics.Id, token);

        // Assert
        result.ParentId.Should().Be(pics.Id);
    }

    [Fact]
    public async Task DeleteAsync_ValidInput_DeletesFolderRecord()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);

        // Act
        await Sut.DeleteAsync(context.OwnerId, docs.Id, token);

        // Assert
        await context.Folders.Received(1).DeleteAsync(context.OwnerId, docs.Id, token);
    }

    [Fact]
    public async Task EnsurePathAsync_NewSegments_ReturnsDeepestFolder()
    {
        // Arrange
        FolderPath path = FolderPath.Create(["A", "B"], 32);

        // Act
        Folder result = await Sut.EnsurePathAsync(context.OwnerId, context.Root.Id, path, token);

        // Assert
        result.Name.Value.Should().Be("B");
    }
}