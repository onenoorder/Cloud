using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Rules;

public class NameUniquenessSpecificationTests
{
    private readonly DomainTestContext context = new();
    private readonly ItemName name = ItemName.Create("Report");

    [Fact]
    public async Task EnsureAvailableForNewAsync_NameFree_DoesNotThrow()
    {
        // Arrange

        // Act
        Func<Task> act = () => context.Names.EnsureAvailableForNewAsync(context.OwnerId, context.Root.Id, name, CancellationToken.None);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task EnsureAvailableForNewAsync_FolderHasName_ThrowsConflict()
    {
        // Arrange
        context.Folders.IsNameTakenAsync(context.OwnerId, context.Root.Id, name, null, Arg.Any<CancellationToken>()).Returns(true);

        // Act
        Func<Task> act = () => context.Names.EnsureAvailableForNewAsync(context.OwnerId, context.Root.Id, name, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task EnsureAvailableForNewAsync_FileHasName_ThrowsConflict()
    {
        // Arrange
        context.Files.IsNameTakenAsync(context.OwnerId, context.Root.Id, name, null, Arg.Any<CancellationToken>()).Returns(true);

        // Act
        Func<Task> act = () => context.Names.EnsureAvailableForNewAsync(context.OwnerId, context.Root.Id, name, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task EnsureAvailableForFolderAsync_Folder_ExcludesItselfFromTheCheck()
    {
        // Arrange
        Folder folder = context.AddFolder("Docs", context.Root);

        // Act
        await context.Names.EnsureAvailableForFolderAsync(folder, context.Root.Id, name, CancellationToken.None);

        // Assert
        await context.Folders.Received(1).IsNameTakenAsync(context.OwnerId, context.Root.Id, name, folder.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureAvailableForFileAsync_File_ExcludesItselfFromTheCheck()
    {
        // Arrange
        FileItem file = context.AddFile("a.txt", context.Root);

        // Act
        await context.Names.EnsureAvailableForFileAsync(file, context.Root.Id, name, CancellationToken.None);

        // Assert
        await context.Files.Received(1).IsNameTakenAsync(context.OwnerId, context.Root.Id, name, file.Id, Arg.Any<CancellationToken>());
    }
}
