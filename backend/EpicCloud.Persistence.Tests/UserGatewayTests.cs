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
}
