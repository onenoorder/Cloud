using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Domain.Contracts.Entities;

namespace EpicCloud.Persistence.Tests;

public sealed class UserGatewayTests : IDisposable
{
    private readonly TestDatabase database = new();

    public void Dispose() => database.Dispose();

    [Fact]
    public async Task AddAsync_NewUser_CanBeFoundById()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        User user = TestData.NewUser();

        // Act
        await gateways.Users.AddAsync(user, default);
        User? found = await database.NewGateways().Users.FindByIdAsync(user.Id, default);

        // Assert
        found.Should().BeEquivalentTo(user);
    }

    [Fact]
    public async Task FindByIdAsync_UnknownId_ReturnsNull()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();

        // Act
        User? found = await gateways.Users.FindByIdAsync(Guid.NewGuid(), default);

        // Assert
        found.Should().BeNull();
    }

    [Theory]
    [InlineData("alice")]
    [InlineData("ALICE")]
    [InlineData("Alice")]
    public async Task FindByUserNameAsync_AnyCasing_ReturnsUser(string lookup)
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        User user = TestData.NewUser("Alice");
        await gateways.Users.AddAsync(user, default);

        // Act
        User? found = await gateways.Users.FindByUserNameAsync(UserName.Create(lookup), default);

        // Assert
        found!.Id.Should().Be(user.Id);
    }

    [Fact]
    public async Task AddAsync_SameNameDifferentCase_ThrowsConflictWithInner()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        await gateways.Users.AddAsync(TestData.NewUser("alice"), default);

        // Act
        Func<Task> act = () => gateways.Users.AddAsync(TestData.NewUser("ALICE"), default);

        // Assert
        (await act.Should().ThrowAsync<ConflictException>()).Which.InnerException.Should().NotBeNull();
    }

    [Fact]
    public async Task AddAsync_AfterConflict_NextOperationStillWorks()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        await gateways.Users.AddAsync(TestData.NewUser("alice"), default);
        await Assert.ThrowsAsync<ConflictException>(() => gateways.Users.AddAsync(TestData.NewUser("ALICE"), default));

        // Act
        Func<Task> act = () => gateways.Users.AddAsync(TestData.NewUser("bob"), default);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task UpdateAsync_ChangedLoginState_IsPersisted()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        User user = TestData.NewUser();
        await gateways.Users.AddAsync(user, default);
        user.RegisterFailedLogin(TestData.Now);
        user.ChangePasswordHash("new-hash");

        // Act
        await gateways.Users.UpdateAsync(user, default);
        User? found = await database.NewGateways().Users.FindByIdAsync(user.Id, default);

        // Assert
        found.Should().BeEquivalentTo(user);
    }

    [Fact]
    public async Task UpdateAsync_UnknownUser_ThrowsNotFound()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();

        // Act
        Func<Task> act = () => gateways.Users.UpdateAsync(TestData.NewUser(), default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task AddAsync_CreatedAtWithOffset_RoundTripsSameInstant()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        User user = TestData.NewUser();

        // Act
        await gateways.Users.AddAsync(user, default);
        User? found = await database.NewGateways().Users.FindByIdAsync(user.Id, default);

        // Assert
        found!.CreatedAt.UtcDateTime.Should().Be(TestData.Now.UtcDateTime);
    }

    [Fact]
    public async Task AddAsync_Admin_PersistsRoleWithoutRootFolderAndMustChangeFlag()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        User admin = TestData.NewAdmin();

        // Act
        await gateways.Users.AddAsync(admin, default);
        User? found = await database.NewGateways().Users.FindByIdAsync(admin.Id, default);

        // Assert
        found.Should().BeEquivalentTo(admin);
        found!.RootFolderId.Should().BeNull();
        found.MustChangePassword.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateAsync_StorageApprovalGrantedAndPasswordChanged_PersistsFlags()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        User user = TestData.NewUser();
        await gateways.Users.AddAsync(user, default);
        user.SetStorageApproved(true);
        user.ChangePasswordHash("new-hash");

        // Act
        await gateways.Users.UpdateAsync(user, default);
        User? found = await database.NewGateways().Users.FindByIdAsync(user.Id, default);

        // Assert
        found!.StorageApproved.Should().BeTrue();
        found.PasswordHash.Should().Be("new-hash");
    }

    [Fact]
    public async Task FindAdminAsync_AdminExists_ReturnsAdmin()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        await gateways.Users.AddAsync(TestData.NewUser(), default);
        await gateways.Users.AddAsync(TestData.NewAdmin(), default);

        // Act
        User? found = await gateways.Users.FindAdminAsync(default);

        // Assert
        found!.IsAdmin.Should().BeTrue();
    }

    [Fact]
    public async Task FindAdminAsync_NoAdmin_ReturnsNull()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        await gateways.Users.AddAsync(TestData.NewUser(), default);

        // Act
        User? found = await gateways.Users.FindAdminAsync(default);

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public async Task ListAsync_SeveralUsers_ReturnsAllSortedByName()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        await gateways.Users.AddAsync(TestData.NewUser("bob"), default);
        await gateways.Users.AddAsync(TestData.NewUser("Alice"), default);

        // Act
        IReadOnlyList<User> result = await gateways.Users.ListAsync(default);

        // Assert
        result.Select(user => user.UserName.Value).Should().Equal("Alice", "bob");
    }

    [Fact]
    public async Task DeleteAsync_UserWithData_RemovesEverythingOfThatUserOnly()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync("alice");
        (User? other, Folder? otherRoot) = await gateways.SeedOwnerAsync("bob");
        Folder docs = TestData.NewFolder(user.Id, root.Id);
        await gateways.Folders.AddAsync(docs, default);
        await gateways.Files.AddAsync(TestData.NewFile(user.Id, docs.Id), default);
        await gateways.Sessions.AddAsync(TestData.NewSession(user.Id, docs.Id), default);
        await gateways.Tokens.AddAsync(TestData.NewToken(user.Id, "t1"), default);
        await gateways.Files.AddAsync(TestData.NewFile(other.Id, otherRoot.Id), default);

        // Act
        await gateways.Users.DeleteAsync(user.Id, default);

        // Assert
        TestGateways check = database.NewGateways();
        (await check.Users.FindByIdAsync(user.Id, default)).Should().BeNull();
        (await check.Folders.FindAsync(user.Id, root.Id, default)).Should().BeNull();
        (await check.Files.SumSizeAsync(user.Id, default)).Should().Be(0);
        (await check.Sessions.ListIdsByOwnerAsync(user.Id, default)).Should().BeEmpty();
        (await check.Tokens.FindByHashAsync("t1", default)).Should().BeNull();
        (await check.Users.FindByIdAsync(other.Id, default)).Should().NotBeNull();
        (await check.Files.SumSizeAsync(other.Id, default)).Should().Be(10);
    }
}