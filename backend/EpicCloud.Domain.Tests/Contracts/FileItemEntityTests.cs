using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Contracts;

public class FileItemEntityTests
{
    [Fact]
    public void Create_ValidData_SetsPropertiesAndModifiedAt()
    {
        // Arrange
        Guid folderId = Guid.NewGuid();

        // Act
        FileItem result = FileItem.Create(Guid.NewGuid(), folderId, ItemName.Create("a.txt"), FileSize.Create(4), "text/plain", TestHashes.Valid, TestClock.Now);

        // Assert
        result.Should().BeEquivalentTo(new { FolderId = folderId, ContentType = "text/plain", ModifiedAt = TestClock.Now, Size = FileSize.Create(4) });
    }

    [Fact]
    public void Rename_NewName_ChangesNameAndModifiedAt()
    {
        // Arrange
        FileItem file = new FileItemBuilder().Build();
        DateTimeOffset later = TestClock.Now.AddMinutes(5);

        // Act
        file.Rename(ItemName.Create("b.txt"), later);

        // Assert
        file.Should().BeEquivalentTo(new { Name = ItemName.Create("b.txt"), ModifiedAt = later });
    }

    [Fact]
    public void MoveTo_NewFolder_ChangesFolderAndModifiedAt()
    {
        // Arrange
        FileItem file = new FileItemBuilder().Build();
        Guid newFolderId = Guid.NewGuid();
        DateTimeOffset later = TestClock.Now.AddMinutes(5);

        // Act
        file.MoveTo(newFolderId, later);

        // Assert
        file.Should().BeEquivalentTo(new { FolderId = newFolderId, ModifiedAt = later });
    }
}
