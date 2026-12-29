using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Contracts;

public class FolderEntityTests
{
    private readonly Guid ownerId = Guid.NewGuid();

    [Fact]
    public void CreateRoot_Owner_ReturnsRootNamedRoot()
    {
        // Arrange

        // Act
        Folder result = Folder.CreateRoot(ownerId);

        // Assert
        result.Should().BeEquivalentTo(new { IsRoot = true, OwnerId = ownerId, ParentId = (Guid?)null });
    }

    [Fact]
    public void Rename_ChildFolder_ChangesName()
    {
        // Arrange
        Folder folder = Folder.CreateChild(ownerId, Guid.NewGuid(), ItemName.Create("a"));

        // Act
        folder.Rename(ItemName.Create("b"));

        // Assert
        folder.Name.Value.Should().Be("b");
    }

    [Fact]
    public void MoveTo_ChildFolder_ChangesParent()
    {
        // Arrange
        Folder folder = Folder.Restore(Guid.NewGuid(), ownerId, Guid.NewGuid(), ItemName.Create("a"));
        Guid newParentId = Guid.NewGuid();

        // Act
        folder.MoveTo(newParentId);

        // Assert
        folder.ParentId.Should().Be(newParentId);
    }

    [Fact]
    public void Rename_Root_ThrowsValidation()
    {
        // Arrange
        Folder root = Folder.CreateRoot(ownerId);

        // Act
        Action act = () => root.Rename(ItemName.Create("x"));

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void MoveTo_Root_ThrowsValidation()
    {
        // Arrange
        Folder root = Folder.CreateRoot(ownerId);

        // Act
        Action act = () => root.MoveTo(Guid.NewGuid());

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void EnsureDeletable_Root_ThrowsValidation()
    {
        // Arrange
        Folder root = Folder.CreateRoot(ownerId);

        // Act
        Action act = root.EnsureDeletable;

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void EnsureDeletable_ChildFolder_DoesNotThrow()
    {
        // Arrange
        Folder folder = Folder.CreateChild(ownerId, Guid.NewGuid(), ItemName.Create("a"));

        // Act
        Action act = folder.EnsureDeletable;

        // Assert
        act.Should().NotThrow();
    }
}
