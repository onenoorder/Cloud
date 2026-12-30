using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Domain.Contracts.Entities;

namespace EpicCloud.Persistence.Tests;

public sealed class FileGatewayTests : IDisposable
{
    private readonly TestDatabase database = new();

    public void Dispose() => database.Dispose();

    [Fact]
    public async Task AddAsync_NewFile_CanBeFoundByOwner()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        FileItem file = TestData.NewFile(user.Id, root.Id);

        // Act
        await gateways.Files.AddAsync(file, default);
        FileItem? found = await gateways.Files.FindAsync(user.Id, file.Id, default);

        // Assert
        found.Should().BeEquivalentTo(file);
    }

    [Fact]
    public async Task FindAsync_OtherOwner_ReturnsNull()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        FileItem file = TestData.NewFile(user.Id, root.Id);
        await gateways.Files.AddAsync(file, default);

        // Act
        FileItem? found = await gateways.Files.FindAsync(Guid.NewGuid(), file.Id, default);

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public async Task ListByFolderAsync_TwoFiles_ReturnsOwnFilesSortedByName()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        await gateways.Files.AddAsync(TestData.NewFile(user.Id, root.Id, "b.txt"), default);
        await gateways.Files.AddAsync(TestData.NewFile(user.Id, root.Id, "A.txt"), default);

        // Act
        IReadOnlyList<FileItem> files = await gateways.Files.ListByFolderAsync(user.Id, root.Id, default);

        // Assert
        files.Select(file => file.Name.Value).Should().Equal("A.txt", "b.txt");
    }

    [Fact]
    public async Task ListByFolderAsync_OtherOwner_ReturnsEmpty()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        await gateways.Files.AddAsync(TestData.NewFile(user.Id, root.Id), default);

        // Act
        IReadOnlyList<FileItem> files = await gateways.Files.ListByFolderAsync(Guid.NewGuid(), root.Id, default);

        // Assert
        files.Should().BeEmpty();
    }

    [Theory]
    [InlineData("a.txt", true)]
    [InlineData("A.TXT", true)]
    [InlineData("b.txt", false)]
    public async Task IsNameTakenAsync_NameInSameFolder_MatchesCaseInsensitively(string name, bool expected)
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        await gateways.Files.AddAsync(TestData.NewFile(user.Id, root.Id, "a.txt"), default);

        // Act
        bool taken = await gateways.Files.IsNameTakenAsync(user.Id, root.Id, ItemName.Create(name), null, default);

        // Assert
        taken.Should().Be(expected);
    }

    [Fact]
    public async Task IsNameTakenAsync_ExcludingItself_ReturnsFalse()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        FileItem file = TestData.NewFile(user.Id, root.Id);
        await gateways.Files.AddAsync(file, default);

        // Act
        bool taken = await gateways.Files.IsNameTakenAsync(user.Id, root.Id, file.Name, file.Id, default);

        // Assert
        taken.Should().BeFalse();
    }

    [Fact]
    public async Task AddAsync_SameNameDifferentCaseInSameFolder_ThrowsConflict()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        await gateways.Files.AddAsync(TestData.NewFile(user.Id, root.Id, "a.txt"), default);

        // Act
        Func<Task> act = () => gateways.Files.AddAsync(TestData.NewFile(user.Id, root.Id, "A.TXT"), default);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task SumSizeAsync_FilesOfTwoOwners_SumsOnlyRequestedOwner()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? alice, Folder? aliceRoot) = await gateways.SeedOwnerAsync("alice");
        (User? bob, Folder? bobRoot) = await gateways.SeedOwnerAsync("bob");
        await gateways.Files.AddAsync(TestData.NewFile(alice.Id, aliceRoot.Id, "a", 10), default);
        await gateways.Files.AddAsync(TestData.NewFile(alice.Id, aliceRoot.Id, "b", 5), default);
        await gateways.Files.AddAsync(TestData.NewFile(bob.Id, bobRoot.Id, "c", 100), default);

        // Act
        long sum = await gateways.Files.SumSizeAsync(alice.Id, default);

        // Assert
        sum.Should().Be(15);
    }

    [Fact]
    public async Task SumSizeAsync_NoFiles_ReturnsZero()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();

        // Act
        long sum = await gateways.Files.SumSizeAsync(Guid.NewGuid(), default);

        // Assert
        sum.Should().Be(0);
    }

    [Fact]
    public async Task UpdateAsync_RenamedAndMoved_IsPersisted()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        Folder folder = TestData.NewFolder(user.Id, root.Id);
        FileItem file = TestData.NewFile(user.Id, root.Id);
        await gateways.Folders.AddAsync(folder, default);
        await gateways.Files.AddAsync(file, default);
        file.Rename(ItemName.Create("New.txt"), TestData.Now.AddMinutes(1));
        file.MoveTo(folder.Id, TestData.Now.AddMinutes(2));

        // Act
        await gateways.Files.UpdateAsync(file, default);
        FileItem? found = await database.NewGateways().Files.FindAsync(user.Id, file.Id, default);

        // Assert
        found.Should().BeEquivalentTo(file);
    }

    [Fact]
    public async Task UpdateAsync_OtherOwnersFile_ThrowsNotFound()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        FileItem file = TestData.NewFile(user.Id, root.Id);
        await gateways.Files.AddAsync(file, default);
        FileItem foreign = FileItemWithOwner(file, Guid.NewGuid());

        // Act
        Func<Task> act = () => gateways.Files.UpdateAsync(foreign, default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_OwnFile_RemovesIt()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        FileItem file = TestData.NewFile(user.Id, root.Id);
        await gateways.Files.AddAsync(file, default);

        // Act
        await gateways.Files.DeleteAsync(user.Id, file.Id, default);

        // Assert
        (await gateways.Files.FindAsync(user.Id, file.Id, default)).Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_OtherOwner_KeepsFile()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        FileItem file = TestData.NewFile(user.Id, root.Id);
        await gateways.Files.AddAsync(file, default);

        // Act
        await gateways.Files.DeleteAsync(Guid.NewGuid(), file.Id, default);

        // Assert
        (await gateways.Files.FindAsync(user.Id, file.Id, default)).Should().NotBeNull();
    }

    private static EpicCloud.Domain.Contracts.Entities.FileItem FileItemWithOwner(EpicCloud.Domain.Contracts.Entities.FileItem file, Guid ownerId) =>
        EpicCloud.Domain.Contracts.Entities.FileItem.Restore(file.Id, ownerId, file.FolderId, file.Name, file.Size, file.ContentType, file.Hash, file.ModifiedAt);

    [Fact]
    public async Task SumSizesByOwnerAsync_FilesOfTwoOwners_ReturnsTotalPerOwner()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? first, Folder? firstRoot) = await gateways.SeedOwnerAsync("alice");
        (User? second, Folder? secondRoot) = await gateways.SeedOwnerAsync("bob");
        await gateways.Files.AddAsync(TestData.NewFile(first.Id, firstRoot.Id, "a.txt", 10), default);
        await gateways.Files.AddAsync(TestData.NewFile(first.Id, firstRoot.Id, "b.txt", 5), default);
        await gateways.Files.AddAsync(TestData.NewFile(second.Id, secondRoot.Id, "c.txt", 7), default);

        // Act
        IReadOnlyDictionary<Guid, long> result = await gateways.Files.SumSizesByOwnerAsync(default);

        // Assert
        result.Should().BeEquivalentTo(new Dictionary<Guid, long> { [first.Id] = 15, [second.Id] = 7 });
    }
}