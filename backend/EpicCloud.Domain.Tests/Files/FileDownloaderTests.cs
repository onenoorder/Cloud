using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Files;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Files;

public class FileDownloaderTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    [Fact]
    public async Task OpenAsync_OwnedFile_ReturnsFileWithContentStream()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        FileItem file = context.AddFile("a.txt", docs);
        using MemoryStream content = new MemoryStream();
        context.Storage.OpenReadAsync(Arg.Any<StorageLocation>(), "a.txt", token).Returns(content);
        FileDownloader sut = new FileDownloader(context.Finder, context.Locations, context.Storage);

        // Act
        FileDownload result = await sut.OpenAsync(context.OwnerId, file.Id, token);

        // Assert
        result.File.Should().BeSameAs(file);
        result.Content.Should().BeSameAs(content);
        await context.Storage.Received(1).OpenReadAsync(context.MatchLocation("Docs"), "a.txt", token);
    }

    [Fact]
    public async Task OpenAsync_MissingFile_ThrowsNotFound()
    {
        // Arrange
        FileDownloader sut = new FileDownloader(context.Finder, context.Locations, context.Storage);

        // Act
        Func<Task> act = () => sut.OpenAsync(context.OwnerId, Guid.NewGuid(), token);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
