using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;
using Microsoft.EntityFrameworkCore;
using EpicCloud.Domain.Contracts.Entities;

namespace EpicCloud.Persistence.Tests;

public sealed class FolderGatewayTests : IDisposable
{
    private readonly TestDatabase database = new();

    public void Dispose() => database.Dispose();

    [Fact]
    public async Task AddAsync_ChildFolder_CanBeFoundByOwner()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        Folder folder = TestData.NewFolder(user.Id, root.Id);

        // Act
        await gateways.Folders.AddAsync(folder, default);
        Folder? found = await gateways.Folders.FindAsync(user.Id, folder.Id, default);

        // Assert
        found.Should().BeEquivalentTo(folder);
    }

    [Fact]
    public async Task FindAsync_OtherOwner_ReturnsNull()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();

        // Act
        Folder? found = await gateways.Folders.FindAsync(Guid.NewGuid(), root.Id, default);

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public async Task ListChildrenAsync_MixedNames_ReturnsOwnChildrenSortedByName()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        await gateways.Folders.AddAsync(TestData.NewFolder(user.Id, root.Id, "beta"), default);
        await gateways.Folders.AddAsync(TestData.NewFolder(user.Id, root.Id, "Alpha"), default);

        // Act
        IReadOnlyList<Folder> children = await gateways.Folders.ListChildrenAsync(user.Id, root.Id, default);

        // Assert
        children.Select(folder => folder.Name.Value).Should().Equal("Alpha", "beta");
    }

    [Fact]
    public async Task ListChildrenAsync_OtherOwner_ReturnsEmpty()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        await gateways.Folders.AddAsync(TestData.NewFolder(user.Id, root.Id), default);

        // Act
        IReadOnlyList<Folder> children = await gateways.Folders.ListChildrenAsync(Guid.NewGuid(), root.Id, default);

        // Assert
        children.Should().BeEmpty();
    }

    [Fact]
    public async Task GetPathAsync_NestedFolder_ReturnsAncestorsTopDownWithoutRoot()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        Folder a = TestData.NewFolder(user.Id, root.Id, "a");
        Folder b = TestData.NewFolder(user.Id, a.Id, "b");
        await gateways.Folders.AddAsync(a, default);
        await gateways.Folders.AddAsync(b, default);

        // Act
        IReadOnlyList<Folder> path = await gateways.Folders.GetPathAsync(user.Id, b.Id, default);

        // Assert
        path.Select(folder => folder.Name.Value).Should().Equal("a", "b");
    }

    [Fact]
    public async Task GetPathAsync_RootFolder_ReturnsEmpty()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();

        // Act
        IReadOnlyList<Folder> path = await gateways.Folders.GetPathAsync(user.Id, root.Id, default);

        // Assert
        path.Should().BeEmpty();
    }

    [Fact]
    public async Task GetPathAsync_OtherOwner_ReturnsEmpty()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        Folder a = TestData.NewFolder(user.Id, root.Id, "a");
        await gateways.Folders.AddAsync(a, default);

        // Act
        IReadOnlyList<Folder> path = await gateways.Folders.GetPathAsync(Guid.NewGuid(), a.Id, default);

        // Assert
        path.Should().BeEmpty();
    }

    [Fact]
    public async Task GetPathAsync_CyclicParents_TerminatesWithEachFolderOnce()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        Folder a = TestData.NewFolder(user.Id, root.Id, "a");
        Folder b = TestData.NewFolder(user.Id, a.Id, "b");
        await gateways.Folders.AddAsync(a, default);
        await gateways.Folders.AddAsync(b, default);
        await gateways.Context.Database.ExecuteSqlAsync($"UPDATE Folders SET ParentId = {b.Id} WHERE Id = {a.Id}");

        // Act
        IReadOnlyList<Folder> path = await gateways.Folders.GetPathAsync(user.Id, b.Id, default);

        // Assert
        path.Should().HaveCount(2);
    }

    [Theory]
    [InlineData("docs", true)]
    [InlineData("DOCS", true)]
    [InlineData("other", false)]
    public async Task IsNameTakenAsync_NameInSameParent_MatchesCaseInsensitively(string name, bool expected)
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        await gateways.Folders.AddAsync(TestData.NewFolder(user.Id, root.Id, "docs"), default);

        // Act
        bool taken = await gateways.Folders.IsNameTakenAsync(user.Id, root.Id, ItemName.Create(name), null, default);

        // Assert
        taken.Should().Be(expected);
    }

    [Fact]
    public async Task IsNameTakenAsync_ExcludingItself_ReturnsFalse()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        Folder folder = TestData.NewFolder(user.Id, root.Id);
        await gateways.Folders.AddAsync(folder, default);

        // Act
        bool taken = await gateways.Folders.IsNameTakenAsync(user.Id, root.Id, folder.Name, folder.Id, default);

        // Assert
        taken.Should().BeFalse();
    }

    [Fact]
    public async Task IsNameTakenAsync_OtherOwner_ReturnsFalse()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        await gateways.Folders.AddAsync(TestData.NewFolder(user.Id, root.Id), default);

        // Act
        bool taken = await gateways.Folders.IsNameTakenAsync(Guid.NewGuid(), root.Id, ItemName.Create("docs"), null, default);

        // Assert
        taken.Should().BeFalse();
    }

    [Fact]
    public async Task AddAsync_SameNameDifferentCaseInSameParent_ThrowsConflict()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        await gateways.Folders.AddAsync(TestData.NewFolder(user.Id, root.Id, "docs"), default);

        // Act
        Func<Task> act = () => gateways.Folders.AddAsync(TestData.NewFolder(user.Id, root.Id, "DOCS"), default);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task AddAsync_UnknownParent_ThrowsStorageExceptionWithInner()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();

        // Act
        Func<Task> act = () => gateways.Folders.AddAsync(TestData.NewFolder(Guid.NewGuid(), Guid.NewGuid()), default);

        // Assert
        (await act.Should().ThrowAsync<StorageException>()).Which.InnerException.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateAsync_RenamedAndMoved_IsPersisted()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        Folder target = TestData.NewFolder(user.Id, root.Id, "target");
        Folder folder = TestData.NewFolder(user.Id, root.Id, "old");
        await gateways.Folders.AddAsync(target, default);
        await gateways.Folders.AddAsync(folder, default);
        folder.Rename(ItemName.Create("New"));
        folder.MoveTo(target.Id);

        // Act
        await gateways.Folders.UpdateAsync(folder, default);
        Folder? found = await database.NewGateways().Folders.FindAsync(user.Id, folder.Id, default);

        // Assert
        found.Should().BeEquivalentTo(folder);
    }

    [Fact]
    public async Task DeleteAsync_FolderWithSubtreeAndFiles_RemovesEverythingBelow()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        Folder a = TestData.NewFolder(user.Id, root.Id, "a");
        Folder b = TestData.NewFolder(user.Id, a.Id, "b");
        await gateways.Folders.AddAsync(a, default);
        await gateways.Folders.AddAsync(b, default);
        await gateways.Files.AddAsync(TestData.NewFile(user.Id, b.Id), default);

        // Act
        await gateways.Folders.DeleteAsync(user.Id, a.Id, default);

        // Assert
        (await gateways.Context.Folders.CountAsync(), await gateways.Context.Files.CountAsync()).Should().Be((1, 0));
    }

    [Fact]
    public async Task DeleteAsync_OtherOwner_KeepsFolder()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        Folder a = TestData.NewFolder(user.Id, root.Id, "a");
        await gateways.Folders.AddAsync(a, default);

        // Act
        await gateways.Folders.DeleteAsync(Guid.NewGuid(), a.Id, default);

        // Assert
        (await gateways.Folders.FindAsync(user.Id, a.Id, default)).Should().NotBeNull();
    }

    [Theory]
    [InlineData("docs")]
    [InlineData("DOCS")]
    [InlineData("Docs")]
    public async Task FindChildAsync_AnyCasing_ReturnsDirectChild(string lookup)
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        Folder docs = TestData.NewFolder(user.Id, root.Id, "Docs");
        await gateways.Folders.AddAsync(docs, default);

        // Act
        Folder? found = await gateways.Folders.FindChildAsync(user.Id, root.Id, ItemName.Create(lookup), default);

        // Assert
        found!.Id.Should().Be(docs.Id);
    }

    [Fact]
    public async Task FindChildAsync_OtherOwnerOrOtherParent_ReturnsNull()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        Folder docs = TestData.NewFolder(user.Id, root.Id, "Docs");
        await gateways.Folders.AddAsync(docs, default);

        // Act
        Folder? otherOwner = await gateways.Folders.FindChildAsync(Guid.NewGuid(), root.Id, ItemName.Create("Docs"), default);
        Folder? otherParent = await gateways.Folders.FindChildAsync(user.Id, docs.Id, ItemName.Create("Docs"), default);

        // Assert
        otherOwner.Should().BeNull();
        otherParent.Should().BeNull();
    }
}