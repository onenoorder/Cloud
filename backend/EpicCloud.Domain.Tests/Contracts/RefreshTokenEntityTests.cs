using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Contracts;

public class RefreshTokenEntityTests
{
    [Fact]
    public void IsActive_FreshToken_ReturnsTrue()
    {
        // Arrange
        RefreshToken token = RefreshToken.Issue(Guid.NewGuid(), "hash", TestClock.Now.AddDays(1));

        // Act
        bool result = token.IsActive(TestClock.Now);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsActive_ExpiredToken_ReturnsFalse()
    {
        // Arrange
        RefreshToken token = RefreshToken.Issue(Guid.NewGuid(), "hash", TestClock.Now);

        // Act
        bool result = token.IsActive(TestClock.Now);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Revoke_ActiveToken_DeactivatesAndKeepsFirstRevocationTime()
    {
        // Arrange
        RefreshToken token = RefreshToken.Issue(Guid.NewGuid(), "hash", TestClock.Now.AddDays(1));
        token.Revoke(TestClock.Now);

        // Act
        token.Revoke(TestClock.Now.AddHours(1));

        // Assert
        token.Should().BeEquivalentTo(new { RevokedAt = (DateTimeOffset?)TestClock.Now });
        token.IsActive(TestClock.Now).Should().BeFalse();
    }

    [Fact]
    public void Restore_StoredValues_KeepsRevocation()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        RefreshToken result = RefreshToken.Restore(Guid.NewGuid(), userId, "hash", TestClock.Now, TestClock.Now);

        // Assert
        result.Should().BeEquivalentTo(new { UserId = userId, TokenHash = "hash", RevokedAt = (DateTimeOffset?)TestClock.Now });
        result.Id.Should().NotBeEmpty();
    }
}
