using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Services.Admin;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Admin;

public sealed class AdminAccessGuardTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly IUserRepository users = Substitute.For<IUserRepository>();
    private readonly AdminAccessGuard sut;

    public AdminAccessGuardTests() => sut = new AdminAccessGuard(users);

    [Fact]
    public async Task EnsureAsync_LocalAdminWithChangedPassword_Passes()
    {
        // Arrange
        TestCaller caller = TestCaller.Admin();
        users.GetByIdAsync(caller.UserId, Ct).Returns(new UserBuilder().Admin().Build());

        // Act
        Func<Task> act = () => sut.EnsureAsync(caller, Ct);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task EnsureAsync_AnonymousCaller_ThrowsUnauthenticated()
    {
        // Arrange
        TestCaller caller = TestCaller.Anonymous();

        // Act
        Func<Task> act = () => sut.EnsureAsync(caller, Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>();
    }

    [Fact]
    public async Task EnsureAsync_RegularUser_ThrowsPermissionDenied()
    {
        // Arrange
        TestCaller caller = TestCaller.Authenticated();

        // Act
        Func<Task> act = () => sut.EnsureAsync(caller, Ct);

        // Assert
        await act.Should().ThrowAsync<PermissionDeniedException>();
        users.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task EnsureAsync_AdminFromRemoteRequest_ThrowsUnauthenticatedLikeInvalidToken()
    {
        // Arrange
        TestCaller caller = TestCaller.Admin(isLocalRequest: false);

        // Act
        Func<Task> act = () => sut.EnsureAsync(caller, Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>().WithMessage("invalid credentials");
    }

    [Fact]
    public async Task EnsureAsync_AdminWithDefaultPassword_ThrowsPasswordChangeRequired()
    {
        // Arrange
        TestCaller caller = TestCaller.Admin();
        users.GetByIdAsync(caller.UserId, Ct).Returns(new UserBuilder().Admin().MustChangePassword().Build());

        // Act
        Func<Task> act = () => sut.EnsureAsync(caller, Ct);

        // Assert
        (await act.Should().ThrowAsync<PermissionDeniedException>()).Which.ErrorCode
            .Should().Be(PermissionDeniedException.AdminPasswordChangeRequiredCode);
    }

    [Fact]
    public void EnsureLocalWhenAdmin_AdminFromRemoteRequest_Throws()
    {
        // Arrange
        User admin = new UserBuilder().Admin().Build();

        // Act
        Action act = () => sut.EnsureLocalWhenAdmin(admin, TestCaller.Admin(isLocalRequest: false));

        // Assert
        act.Should().Throw<UnauthenticatedException>();
    }

    [Fact]
    public void EnsureLocalWhenAdmin_AdminFromLocalRequest_Passes()
    {
        // Arrange
        User admin = new UserBuilder().Admin().Build();

        // Act
        Action act = () => sut.EnsureLocalWhenAdmin(admin, TestCaller.Admin());

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureLocalWhenAdmin_RegularUserFromRemoteRequest_Passes()
    {
        // Arrange
        User user = new UserBuilder().Build();

        // Act
        Action act = () => sut.EnsureLocalWhenAdmin(user, new TestCaller(true, user.Id, Framework.Security.UserRole.User, false));

        // Assert
        act.Should().NotThrow();
    }
}
