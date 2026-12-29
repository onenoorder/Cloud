using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Rules;

public class StorageLocationsTests
{
    private readonly StorageLocation location = new(Guid.NewGuid(), ["a", "b"]);

    [Fact]
    public void Child_AppendsName_ReturnsDeeperLocation()
    {
        // Arrange

        // Act
        StorageLocation result = StorageLocations.Child(location, "c");

        // Assert
        result.FolderNames.Should().Equal("a", "b", "c");
    }

    [Fact]
    public void Parent_RemovesLastName_ReturnsShallowerLocation()
    {
        // Arrange

        // Act
        StorageLocation result = StorageLocations.Parent(location);

        // Assert
        result.FolderNames.Should().Equal("a");
    }

    [Fact]
    public void Renamed_ReplacesLastName_KeepsOwner()
    {
        // Arrange

        // Act
        StorageLocation result = StorageLocations.Renamed(location, "x");

        // Assert
        result.Should().BeEquivalentTo(new StorageLocation(location.OwnerId, ["a", "x"]));
    }

    [Fact]
    public void NameOf_Location_ReturnsLastName()
    {
        // Arrange

        // Act
        string result = StorageLocations.NameOf(location);

        // Assert
        result.Should().Be("b");
    }
}
