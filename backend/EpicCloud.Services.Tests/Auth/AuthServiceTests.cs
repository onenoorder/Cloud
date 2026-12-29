using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using EpicCloud.Services.Auth;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Auth;

public sealed class AuthServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly IUserRepository users = Substitute.For<IUserRepository>();
    private readonly IPasswordPolicy policy = Substitute.For<IPasswordPolicy>();
    private readonly IPasswordHasher hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService tokens = Substitute.For<ITokenService>();
    private readonly ILoginAuthenticator authenticator = Substitute.For<ILoginAuthenticator>();
    private readonly IAuthTokenIssuer issuer = Substitute.For<IAuthTokenIssuer>();
    private readonly AuthService sut;

    public AuthServiceTests()
    {
        sut = new AuthService(users, policy, hasher, tokens, authenticator, issuer, new FixedClock());
        tokens.HashRefreshToken("raw").Returns("hash");
        hasher.Hash(Arg.Any<string>()).Returns("new-hash");
    }

    [Fact]
    public async Task RegisterAsync_ValidRequest_RegistersUserAndIssuesTokens()
    {
        // Arrange
        User user = new UserBuilder().Build();
        AuthResultDto expected = new AuthResultDto("a", "r", FixedClock.Default, "alice");
        users.RegisterAsync(UserName.Create("alice"), "new-hash", Ct).Returns(user);
        issuer.IssueAsync(user, Ct).Returns(expected);

        // Act
        AuthResultDto result = await sut.RegisterAsync(new RegisterDto("alice", "long-enough-password"), Ct);

        // Assert
        result.Should().BeSameAs(expected);
        policy.Received(1).EnsureAcceptable("long-enough-password");
    }

    [Fact]
    public async Task RegisterAsync_WeakPassword_ThrowsAndDoesNotRegister()
    {
        // Arrange
        policy.When(p => p.EnsureAcceptable("weak")).Throw(new ValidationException("weak"));

        // Act
        Func<Task<AuthResultDto>> act = () => sut.RegisterAsync(new RegisterDto("alice", "weak"), Ct);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        await users.DidNotReceiveWithAnyArgs().RegisterAsync(default!, default!, default);
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_IssuesTokensForAuthenticatedUser()
    {
        // Arrange
        User user = new UserBuilder().Build();
        LoginDto request = new LoginDto("alice", "pw", "127.0.0.1");
        AuthResultDto expected = new AuthResultDto("a", "r", FixedClock.Default, "alice");
        authenticator.AuthenticateAsync(request, Ct).Returns(user);
        issuer.IssueAsync(user, Ct).Returns(expected);

        // Act
        AuthResultDto result = await sut.LoginAsync(request, Ct);

        // Assert
        result.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task RefreshTokenAsync_ActiveToken_RevokesOldAndIssuesNewPair()
    {
        // Arrange
        RefreshToken token = new RefreshTokenBuilder().Build();
        User user = new UserBuilder().Build();
        AuthResultDto expected = new AuthResultDto("a", "r", FixedClock.Default, "alice");
        users.FindRefreshTokenAsync("hash", Ct).Returns(token);
        users.GetByIdAsync(token.UserId, Ct).Returns(user);
        issuer.IssueAsync(user, Ct).Returns(expected);

        // Act
        AuthResultDto result = await sut.RefreshTokenAsync(new RefreshTokenDto("raw"), Ct);

        // Assert
        result.Should().BeSameAs(expected);
        token.RevokedAt.Should().Be(FixedClock.Default);
        await users.Received(1).UpdateRefreshTokenAsync(token, Ct);
    }

    [Fact]
    public async Task RefreshTokenAsync_UnknownToken_ThrowsUnauthenticated()
    {
        // Arrange
        users.FindRefreshTokenAsync("hash", Ct).Returns((RefreshToken?)null);

        // Act
        Func<Task<AuthResultDto>> act = () => sut.RefreshTokenAsync(new RefreshTokenDto("raw"), Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>().WithMessage("invalid credentials");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RefreshTokenAsync_RevokedOrExpiredToken_ThrowsUnauthenticated(bool revoked)
    {
        // Arrange
        RefreshTokenBuilder builder = new RefreshTokenBuilder();
        RefreshToken token = revoked ? builder.RevokedAt(FixedClock.Default).Build() : builder.ExpiringAt(FixedClock.Default).Build();
        users.FindRefreshTokenAsync("hash", Ct).Returns(token);

        // Act
        Func<Task<AuthResultDto>> act = () => sut.RefreshTokenAsync(new RefreshTokenDto("raw"), Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>();
        await users.DidNotReceiveWithAnyArgs().UpdateRefreshTokenAsync(default!, default);
    }

    [Fact]
    public async Task LogoutAsync_KnownToken_RevokesIt()
    {
        // Arrange
        RefreshToken token = new RefreshTokenBuilder().Build();
        users.FindRefreshTokenAsync("hash", Ct).Returns(token);

        // Act
        await sut.LogoutAsync(new LogoutDto("raw"), Ct);

        // Assert
        token.RevokedAt.Should().Be(FixedClock.Default);
        await users.Received(1).UpdateRefreshTokenAsync(token, Ct);
    }

    [Fact]
    public async Task LogoutAsync_UnknownToken_DoesNothing()
    {
        // Arrange
        users.FindRefreshTokenAsync("hash", Ct).Returns((RefreshToken?)null);

        // Act
        await sut.LogoutAsync(new LogoutDto("raw"), Ct);

        // Assert
        await users.DidNotReceiveWithAnyArgs().UpdateRefreshTokenAsync(default!, default);
    }

    [Fact]
    public async Task ChangePasswordAsync_ValidRequest_UpdatesHashAndRevokesAllTokens()
    {
        // Arrange
        User user = new UserBuilder().Build();
        TestCaller caller = new TestCaller(true, user.Id);
        users.GetByIdAsync(user.Id, Ct).Returns(user);
        hasher.Verify("old", "stored-hash").Returns(true);

        // Act
        await sut.ChangePasswordAsync(caller, new ChangePasswordDto("old", "new-long-password"), Ct);

        // Assert
        user.PasswordHash.Should().Be("new-hash");
        await users.Received(1).UpdateAsync(user, Ct);
        await users.Received(1).RevokeAllRefreshTokensAsync(user.Id, Ct);
    }

    [Fact]
    public async Task ChangePasswordAsync_AnonymousCaller_ThrowsUnauthenticated()
    {
        // Arrange
        TestCaller caller = TestCaller.Anonymous();

        // Act
        Func<Task> act = () => sut.ChangePasswordAsync(caller, new ChangePasswordDto("old", "new"), Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>();
    }

    [Fact]
    public async Task ChangePasswordAsync_WrongCurrentPassword_ThrowsUnauthenticatedWithoutChanges()
    {
        // Arrange
        User user = new UserBuilder().Build();
        users.GetByIdAsync(user.Id, Ct).Returns(user);
        hasher.Verify("bad", "stored-hash").Returns(false);

        // Act
        Func<Task> act = () => sut.ChangePasswordAsync(new TestCaller(true, user.Id), new ChangePasswordDto("bad", "new-long-password"), Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>().WithMessage("invalid credentials");
        await users.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task ChangePasswordAsync_WeakNewPassword_ThrowsValidationWithoutChanges()
    {
        // Arrange
        User user = new UserBuilder().Build();
        users.GetByIdAsync(user.Id, Ct).Returns(user);
        hasher.Verify("old", "stored-hash").Returns(true);
        policy.When(p => p.EnsureAcceptable("weak")).Throw(new ValidationException("weak"));

        // Act
        Func<Task> act = () => sut.ChangePasswordAsync(new TestCaller(true, user.Id), new ChangePasswordDto("old", "weak"), Ct);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        user.PasswordHash.Should().Be("stored-hash");
    }
}
