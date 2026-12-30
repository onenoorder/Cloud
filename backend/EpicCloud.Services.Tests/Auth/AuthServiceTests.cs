using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Admin;
using EpicCloud.Services.Auth;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Auth;

public sealed class AuthServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static AuthResultDto Result() => new("a", "r", FixedClock.Default, "alice", UserRole.User, true, false);

    private readonly IUserRepository users = Substitute.For<IUserRepository>();
    private readonly IPasswordPolicy policy = Substitute.For<IPasswordPolicy>();
    private readonly IPasswordHasher hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService tokens = Substitute.For<ITokenService>();
    private readonly ILoginAuthenticator authenticator = Substitute.For<ILoginAuthenticator>();
    private readonly IAuthTokenIssuer issuer = Substitute.For<IAuthTokenIssuer>();
    private readonly IAdminAccessGuard adminGuard = Substitute.For<IAdminAccessGuard>();
    private readonly TestCaller local = TestCaller.Anonymous();
    private readonly AuthService sut;

    public AuthServiceTests()
    {
        sut = new AuthService(users, policy, hasher, tokens, authenticator, issuer, adminGuard, new FixedClock());
        tokens.HashRefreshToken("raw").Returns("hash");
        hasher.Hash(Arg.Any<string>()).Returns("new-hash");
    }

    [Fact]
    public async Task RegisterAsync_ValidRequest_RegistersUserAndIssuesTokens()
    {
        // Arrange
        User user = new UserBuilder().Build();
        AuthResultDto expected = Result();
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
        AuthResultDto expected = Result();
        authenticator.AuthenticateAsync(request, true, Ct).Returns(user);
        issuer.IssueAsync(user, Ct).Returns(expected);

        // Act
        AuthResultDto result = await sut.LoginAsync(local, request, Ct);

        // Assert
        result.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task RefreshTokenAsync_ActiveToken_RevokesOldAndIssuesNewPair()
    {
        // Arrange
        RefreshToken token = new RefreshTokenBuilder().Build();
        User user = new UserBuilder().Build();
        AuthResultDto expected = Result();
        users.FindRefreshTokenAsync("hash", Ct).Returns(token);
        users.GetByIdAsync(token.UserId, Ct).Returns(user);
        issuer.IssueAsync(user, Ct).Returns(expected);

        // Act
        AuthResultDto result = await sut.RefreshTokenAsync(local, new RefreshTokenDto("raw"), Ct);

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
        Func<Task<AuthResultDto>> act = () => sut.RefreshTokenAsync(local, new RefreshTokenDto("raw"), Ct);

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
        Func<Task<AuthResultDto>> act = () => sut.RefreshTokenAsync(local, new RefreshTokenDto("raw"), Ct);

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
    public async Task ChangePasswordAsync_WrongCurrentPassword_ThrowsValidationWithoutChanges()
    {
        // Arrange
        User user = new UserBuilder().Build();
        users.GetByIdAsync(user.Id, Ct).Returns(user);
        hasher.Verify("bad", "stored-hash").Returns(false);

        // Act
        Func<Task> act = () => sut.ChangePasswordAsync(new TestCaller(true, user.Id), new ChangePasswordDto("bad", "new-long-password"), Ct);

        // Assert
        await act.Should().ThrowAsync<ValidationException>().WithMessage("The current password is incorrect.");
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

    [Theory]
    [InlineData("admin")]
    [InlineData("Admin")]
    [InlineData("ADMIN")]
    public async Task RegisterAsync_ReservedAdminName_ThrowsConflictWithoutRegistering(string name)
    {
        // Arrange
        RegisterDto request = new RegisterDto(name, "long-enough-password");

        // Act
        Func<Task<AuthResultDto>> act = () => sut.RegisterAsync(request, Ct);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        await users.DidNotReceiveWithAnyArgs().RegisterAsync(default!, default!, default);
    }

    [Fact]
    public async Task RefreshTokenAsync_AdminTokenFromRemoteRequest_ThrowsAndKeepsTokenActive()
    {
        // Arrange
        RefreshToken token = new RefreshTokenBuilder().Build();
        User admin = new UserBuilder().Admin().Build();
        users.FindRefreshTokenAsync("hash", Ct).Returns(token);
        users.GetByIdAsync(token.UserId, Ct).Returns(admin);
        adminGuard.When(g => g.EnsureLocalWhenAdmin(admin, Arg.Any<ICallerContext>())).Throw(new UnauthenticatedException("invalid credentials"));

        // Act
        Func<Task<AuthResultDto>> act = () => sut.RefreshTokenAsync(local, new RefreshTokenDto("raw"), Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>();
        token.RevokedAt.Should().BeNull();
        await issuer.DidNotReceiveWithAnyArgs().IssueAsync(default!, default);
    }

    [Fact]
    public async Task GetCurrentUserAsync_AuthenticatedCaller_ReturnsProfile()
    {
        // Arrange
        User user = new UserBuilder().Unapproved().MustChangePassword().Build();
        users.GetByIdAsync(user.Id, Ct).Returns(user);

        // Act
        CurrentUserDto result = await sut.GetCurrentUserAsync(new TestCaller(true, user.Id), Ct);

        // Assert
        result.Should().Be(new CurrentUserDto("alice", UserRole.User, false, true));
    }

    [Fact]
    public async Task GetCurrentUserAsync_AnonymousCaller_ThrowsUnauthenticated()
    {
        // Arrange
        TestCaller caller = TestCaller.Anonymous();

        // Act
        Func<Task<CurrentUserDto>> act = () => sut.GetCurrentUserAsync(caller, Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>();
    }

    [Fact]
    public async Task GetCurrentUserAsync_AdminFromRemoteRequest_Throws()
    {
        // Arrange
        User admin = new UserBuilder().Admin().Build();
        TestCaller caller = new TestCaller(true, admin.Id, UserRole.Admin, false);
        users.GetByIdAsync(admin.Id, Ct).Returns(admin);
        adminGuard.When(g => g.EnsureLocalWhenAdmin(admin, caller)).Throw(new UnauthenticatedException("invalid credentials"));

        // Act
        Func<Task<CurrentUserDto>> act = () => sut.GetCurrentUserAsync(caller, Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>();
    }

    [Fact]
    public async Task ChangePasswordAsync_AdminWithDefaultPassword_ClearsMustChangeFlag()
    {
        // Arrange
        User admin = new UserBuilder().Admin().MustChangePassword().Build();
        users.GetByIdAsync(admin.Id, Ct).Returns(admin);
        hasher.Verify("admin", "stored-hash").Returns(true);

        // Act
        await sut.ChangePasswordAsync(new TestCaller(true, admin.Id, UserRole.Admin), new ChangePasswordDto("admin", "new-long-password"), Ct);

        // Assert
        admin.MustChangePassword.Should().BeFalse();
        adminGuard.Received(1).EnsureLocalWhenAdmin(admin, Arg.Any<ICallerContext>());
    }

    [Fact]
    public async Task ChangePasswordAsync_AdminFromRemoteRequest_ThrowsWithoutChanges()
    {
        // Arrange
        User admin = new UserBuilder().Admin().Build();
        users.GetByIdAsync(admin.Id, Ct).Returns(admin);
        adminGuard.When(g => g.EnsureLocalWhenAdmin(admin, Arg.Any<ICallerContext>())).Throw(new UnauthenticatedException("invalid credentials"));

        // Act
        Func<Task> act = () => sut.ChangePasswordAsync(new TestCaller(true, admin.Id, UserRole.Admin, false), new ChangePasswordDto("old", "new-long-password"), Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>();
        await users.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }
}