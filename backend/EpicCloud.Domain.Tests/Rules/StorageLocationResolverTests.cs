using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Rules;

public class StorageLocationResolverTests
{
    private readonly DomainTestContext context = new();

    [Fact]
    public async Task OfFolderAsync_NestedFolder_ReturnsNamesFromTopDown()
    {
        // Arrange
        Folder documents = context.AddFolder("Documents", context.Root);
        Folder invoices = context.AddFolder("Invoices", documents);

        // Act
        StorageLocation result = await context.Locations.OfFolderAsync(context.OwnerId, invoices.Id, CancellationToken.None);

        // Assert
        result.Should().BeEquivalentTo(new StorageLocation(context.OwnerId, ["Documents", "Invoices"]));
    }

    [Fact]
    public async Task OfFolderAsync_RootFolder_ReturnsEmptyNames()
    {
        // Arrange

        // Act
        StorageLocation result = await context.Locations.OfFolderAsync(context.OwnerId, context.Root.Id, CancellationToken.None);

        // Assert
        result.FolderNames.Should().BeEmpty();
    }
}
