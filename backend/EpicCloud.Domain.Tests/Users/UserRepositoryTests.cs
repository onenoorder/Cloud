using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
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

    private UserRepository Sut => new(context.Registrar, context.Finder, context.Users, context.RefreshTokens, context.Clock);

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
}
