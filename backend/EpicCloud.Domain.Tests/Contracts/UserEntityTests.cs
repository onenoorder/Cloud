using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Contracts;

public class UserEntityTests
{
    [Fact]
    public void Register_NewUser_HasNoFailedLogins()
    {
        // Arrange

        // Act
        User result = User.Register(UserName.Create("alice"), "hash", Guid.NewGuid(), 10, TestClock.Now);

        // Assert
        result.Should().BeEquivalentTo(new { FailedLoginCount = 0, QuotaBytes = 10L, LockedUntil = (DateTimeOffset?)null, CreatedAt = TestClock.Now });
    }

    [Fact]
    public void RegisterFailedLogin_BelowThreshold_DoesNotLock()
    {
        // Arrange
        User user = new UserBuilder().Build();

        // Act
        user.RegisterFailedLogin(TestClock.Now);

        // Assert
        user.IsLockedOut(TestClock.Now).Should().BeFalse();
    }

    [Theory]
    [InlineData(5, 1)]
    [InlineData(6, 2)]
    [InlineData(20, 15)]
    public void RegisterFailedLogin_AtOrAboveThreshold_LocksWithBackoff(int failures, int expectedMinutes)
    {
        // Arrange
        User user = User.Restore(Guid.NewGuid(), UserName.Create("alice"), "hash", Guid.NewGuid(), 10, TestClock.Now, failures - 1, null);

        // Act
        user.RegisterFailedLogin(TestClock.Now);

        // Assert
        user.LockedUntil.Should().Be(TestClock.Now.AddMinutes(expectedMinutes));
        user.IsLockedOut(TestClock.Now).Should().BeTrue();
    }

    [Fact]
    public void RegisterSuccessfulLogin_LockedUser_ResetsCounterAndLock()
    {
        // Arrange
        User user = User.Restore(Guid.NewGuid(), UserName.Create("alice"), "hash", Guid.NewGuid(), 10, TestClock.Now, 7, TestClock.Now.AddMinutes(9));

        // Act
        user.RegisterSuccessfulLogin();

        // Assert
        user.Should().BeEquivalentTo(new { FailedLoginCount = 0, LockedUntil = (DateTimeOffset?)null });
    }

    [Fact]
    public void ChangePasswordHash_NewHash_ReplacesHash()
    {
        // Arrange
        User user = new UserBuilder().Build();

        // Act
        user.ChangePasswordHash("new");

        // Assert
        user.PasswordHash.Should().Be("new");
    }
}
