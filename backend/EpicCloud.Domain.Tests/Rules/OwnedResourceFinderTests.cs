using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Rules;

public class OwnedResourceFinderTests
{
    private readonly DomainTestContext context = new();

    [Fact]
    public async Task GetFolderAsync_OwnedFolder_ReturnsFolder()
    {
        // Arrange
        Folder folder = context.AddFolder("Docs", context.Root);

        // Act
        Folder result = await context.Finder.GetFolderAsync(context.OwnerId, folder.Id, CancellationToken.None);

        // Assert
        result.Should().BeSameAs(folder);
    }

    [Fact]
    public async Task GetFolderAsync_ForeignOrMissingFolder_ThrowsNotFound()
    {
        // Arrange
        Folder folder = context.AddFolder("Docs", context.Root);

        // Act
        Func<Task> act = () => context.Finder.GetFolderAsync(Guid.NewGuid(), folder.Id, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetFileAsync_OwnedFile_ReturnsFile()
    {
        // Arrange
        FileItem file = context.AddFile("a.txt", context.Root);

        // Act
        FileItem result = await context.Finder.GetFileAsync(context.OwnerId, file.Id, CancellationToken.None);

        // Assert
        result.Should().BeSameAs(file);
    }

    [Fact]
    public async Task GetFileAsync_MissingFile_ThrowsNotFound()
    {
        // Arrange

        // Act
        Func<Task> act = () => context.Finder.GetFileAsync(context.OwnerId, Guid.NewGuid(), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetSessionAsync_OwnedSession_ReturnsSession()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b, context.Root);

        // Act
        UploadSession result = await context.Finder.GetSessionAsync(context.OwnerId, session.Id, CancellationToken.None);

        // Assert
        result.Should().BeSameAs(session);
    }

    [Fact]
    public async Task GetSessionAsync_MissingSession_ThrowsNotFound()
    {
        // Arrange

        // Act
        Func<Task> act = () => context.Finder.GetSessionAsync(context.OwnerId, Guid.NewGuid(), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetUserAsync_MissingUser_ThrowsNotFound()
    {
        // Arrange

        // Act
        Func<Task> act = () => context.Finder.GetUserAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetRootFolderAsync_ExistingUser_ReturnsRootFolder()
    {
        // Arrange
        context.AddUser(100);

        // Act
        Folder result = await context.Finder.GetRootFolderAsync(context.OwnerId, CancellationToken.None);

        // Assert
        result.Should().BeSameAs(context.Root);
    }

    [Fact]
    public async Task GetRootFolderAsync_AdminWithoutRootFolder_ThrowsNotFound()
    {
        // Arrange
        User admin = new UserBuilder().AsAdmin().WithId(context.OwnerId).Build();
        context.Users.FindByIdAsync(context.OwnerId, Arg.Any<CancellationToken>()).Returns(admin);

        // Act
        Func<Task> act = () => context.Finder.GetRootFolderAsync(context.OwnerId, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}