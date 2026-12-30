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

public sealed class LoginAuthenticatorTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly IUserRepository users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher hasher = Substitute.For<IPasswordHasher>();
    private readonly ILoginTimingEqualizer equalizer = Substitute.For<ILoginTimingEqualizer>();
    private readonly LoginAuthenticator sut;

    public LoginAuthenticatorTests() =>
        sut = new LoginAuthenticator(users, hasher, equalizer, new FixedClock());

    [Fact]
    public async Task AuthenticateAsync_CorrectPassword_ReturnsUserAndResetsFailures()
    {
        // Arrange
        User user = new UserBuilder().WithFailedLogins(2).Build();
        users.FindByUserNameAsync(UserName.Create("alice"), Ct).Returns(user);
        hasher.Verify("pw", "stored-hash").Returns(true);

        // Act
        User result = await sut.AuthenticateAsync(new LoginDto("alice", "pw", "ip"), true, Ct);

        // Assert
        result.Should().BeSameAs(user);
        user.FailedLoginCount.Should().Be(0);
        await users.Received(1).UpdateAsync(user, Ct);
    }

    [Fact]
    public async Task AuthenticateAsync_WrongPassword_RegistersFailureAndThrowsGenericError()
    {
        // Arrange
        User user = new UserBuilder().Build();
        users.FindByUserNameAsync(UserName.Create("alice"), Ct).Returns(user);
        hasher.Verify("bad", "stored-hash").Returns(false);

        // Act
        Func<Task<User>> act = () => sut.AuthenticateAsync(new LoginDto("alice", "bad", "ip"), true, Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>().WithMessage("invalid credentials");
        user.FailedLoginCount.Should().Be(1);
        await users.Received(1).UpdateAsync(user, Ct);
    }

    [Fact]
    public async Task AuthenticateAsync_UnknownUser_VerifiesDummyAndThrowsGenericError()
    {
        // Arrange
        users.FindByUserNameAsync(UserName.Create("alice"), Ct).Returns((User?)null);

        // Act
        Func<Task<User>> act = () => sut.AuthenticateAsync(new LoginDto("alice", "pw", "ip"), true, Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>().WithMessage("invalid credentials");
        equalizer.Received(1).VerifyAgainstDummy("pw");
        await users.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task AuthenticateAsync_InvalidUserNameFormat_ThrowsSameGenericErrorWithoutLookup()
    {
        // Arrange
        LoginDto request = new LoginDto("a b", "pw", "ip");

        // Act
        Func<Task<User>> act = () => sut.AuthenticateAsync(request, true, Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>().WithMessage("invalid credentials");
        equalizer.Received(1).VerifyAgainstDummy("pw");
        await users.DidNotReceiveWithAnyArgs().FindByUserNameAsync(default!, default);
    }

    [Fact]
    public async Task AuthenticateAsync_LockedOutUserWithCorrectPassword_ThrowsGenericErrorWithoutUpdate()
    {
        // Arrange
        User user = new UserBuilder().LockedUntil(FixedClock.Default.AddMinutes(5)).Build();
        users.FindByUserNameAsync(UserName.Create("alice"), Ct).Returns(user);
        hasher.Verify("pw", "stored-hash").Returns(true);

        // Act
        Func<Task<User>> act = () => sut.AuthenticateAsync(new LoginDto("alice", "pw", "ip"), true, Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>().WithMessage("invalid credentials");
        await users.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task AuthenticateAsync_AdminFromLocalRequest_ReturnsAdmin()
    {
        // Arrange
        User admin = new UserBuilder().Named("admin").Admin().Build();
        users.FindByUserNameAsync(UserName.Create("admin"), Ct).Returns(admin);
        hasher.Verify("pw", "stored-hash").Returns(true);

        // Act
        User result = await sut.AuthenticateAsync(new LoginDto("admin", "pw", "ip"), true, Ct);

        // Assert
        result.Should().BeSameAs(admin);
    }

    [Fact]
    public async Task AuthenticateAsync_AdminFromRemoteRequest_RejectsWithoutPasswordCheckOrLockoutCount()
    {
        // Arrange
        User admin = new UserBuilder().Named("admin").Admin().Build();
        users.FindByUserNameAsync(UserName.Create("admin"), Ct).Returns(admin);
        hasher.Verify("pw", "stored-hash").Returns(true);

        // Act
        Func<Task<User>> act = () => sut.AuthenticateAsync(new LoginDto("admin", "pw", "ip"), false, Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>().WithMessage("invalid credentials");
        hasher.DidNotReceiveWithAnyArgs().Verify(default!, default!);
        admin.FailedLoginCount.Should().Be(0);
        await users.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task AuthenticateAsync_RegularUserFromRemoteRequest_StillSucceeds()
    {
        // Arrange
        User user = new UserBuilder().Build();
        users.FindByUserNameAsync(UserName.Create("alice"), Ct).Returns(user);
        hasher.Verify("pw", "stored-hash").Returns(true);

        // Act
        User result = await sut.AuthenticateAsync(new LoginDto("alice", "pw", "ip"), false, Ct);

        // Assert
        result.Should().BeSameAs(user);
    }
}