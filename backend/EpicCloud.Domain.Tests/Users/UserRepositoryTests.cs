using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Passwords;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Domain.Users;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Users;

public class UserRepositoryTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    private UserRepository Sut => new(context.Registrar, context.Lister, context.AccessSetter, context.QuotaSetter, context.UserDeleter, context.Finder, context.Users, context.RefreshTokens, context.Clock);

    [Fact]
    public async Task RegisterAsync_NewName_ReturnsRegisteredUser()
    {
        // Arrange

        // Act
        User result = await Sut.RegisterAsync(UserName.Create("bob"), "hash", token);

        // Assert
        result.UserName.Value.Should().Be("bob");
    }

    [Fact]
    public async Task FindByUserNameAsync_ExistingUser_ReturnsUser()
    {
        // Arrange
        User user = context.AddUser(10);
        context.Users.FindByUserNameAsync(user.UserName, token).Returns(user);

        // Act
        User? result = await Sut.FindByUserNameAsync(user.UserName, token);

        // Assert
        result.Should().BeSameAs(user);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingUser_ReturnsUser()
    {
        // Arrange
        User user = context.AddUser(10);

        // Act
        User result = await Sut.GetByIdAsync(user.Id, token);

        // Assert
        result.Should().BeSameAs(user);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownUser_ThrowsNotFound()
    {
        // Arrange

        // Act
        Func<Task> act = () => Sut.GetByIdAsync(Guid.NewGuid(), token);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateAsync_User_UpdatesViaGateway()
    {
        // Arrange
        User user = context.AddUser(10);

        // Act
        await Sut.UpdateAsync(user, token);

        // Assert
        await context.Users.Received(1).UpdateAsync(user, token);
    }

    [Fact]
    public async Task AddRefreshTokenAsync_Token_AddsViaGateway()
    {
        // Arrange
        RefreshToken refreshToken = RefreshToken.Issue(Guid.NewGuid(), "hash", TestClock.Now);

        // Act
        await Sut.AddRefreshTokenAsync(refreshToken, token);

        // Assert
        await context.RefreshTokens.Received(1).AddAsync(refreshToken, token);
    }

    [Fact]
    public async Task FindRefreshTokenAsync_Hash_ReturnsToken()
    {
        // Arrange
        RefreshToken refreshToken = RefreshToken.Issue(Guid.NewGuid(), "hash", TestClock.Now);
        context.RefreshTokens.FindByHashAsync("hash", token).Returns(refreshToken);

        // Act
        RefreshToken? result = await Sut.FindRefreshTokenAsync("hash", token);

        // Assert
        result.Should().BeSameAs(refreshToken);
    }

    [Fact]
    public async Task UpdateRefreshTokenAsync_Token_UpdatesViaGateway()
    {
        // Arrange
        RefreshToken refreshToken = RefreshToken.Issue(Guid.NewGuid(), "hash", TestClock.Now);

        // Act
        await Sut.UpdateRefreshTokenAsync(refreshToken, token);

        // Assert
        await context.RefreshTokens.Received(1).UpdateAsync(refreshToken, token);
    }

    [Fact]
    public async Task RevokeAllRefreshTokensAsync_User_RevokesWithCurrentTime()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        await Sut.RevokeAllRefreshTokensAsync(userId, token);

        // Assert
        await context.RefreshTokens.Received(1).RevokeAllAsync(userId, TestClock.Now, token);
    }

    [Fact]
    public async Task RegisterAdminAsync_NewName_ReturnsAdmin()
    {
        // Arrange

        // Act
        User result = await Sut.RegisterAdminAsync(UserName.Create("admin"), "hash", token);

        // Assert
        result.IsAdmin.Should().BeTrue();
    }

    [Fact]
    public async Task FindAdminAsync_AdminExists_ReturnsAdmin()
    {
        // Arrange
        User admin = new UserBuilder().AsAdmin().Build();
        context.Users.FindAdminAsync(token).Returns(admin);

        // Act
        User? result = await Sut.FindAdminAsync(token);

        // Assert
        result.Should().BeSameAs(admin);
    }

    [Fact]
    public async Task ListAsync_Users_ReturnsUsage()
    {
        // Arrange
        User user = new UserBuilder().Build();
        context.Users.ListAsync(token).Returns([user]);

        // Act
        IReadOnlyList<UserUsage> result = await Sut.ListAsync(token);

        // Assert
        result.Should().ContainSingle().Which.User.Should().BeSameAs(user);
    }

    [Fact]
    public async Task SetStorageAccessAsync_Grant_ReturnsUpdatedUsage()
    {
        // Arrange
        User user = context.AddUnapprovedUser();

        // Act
        UserUsage result = await Sut.SetStorageAccessAsync(user.Id, true, token);

        // Assert
        result.User.StorageApproved.Should().BeTrue();
    }

    [Fact]
    public async Task SetQuotaAsync_RegularUser_ReturnsUpdatedUsage()
    {
        // Arrange
        User user = context.AddUser(100);

        // Act
        UserUsage result = await Sut.SetQuotaAsync(user.Id, 500, token);

        // Assert
        result.User.QuotaBytes.Should().Be(500);
    }

    [Fact]
    public async Task DeleteAsync_RegularUser_DeletesUserRows()
    {
        // Arrange
        User user = context.AddUser(10);

        // Act
        await Sut.DeleteAsync(user.Id, token);

        // Assert
        await context.Users.Received(1).DeleteAsync(user.Id, token);
    }
}