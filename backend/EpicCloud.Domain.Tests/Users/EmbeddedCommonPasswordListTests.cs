using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Passwords;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Domain.Users;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Users;

public class EmbeddedCommonPasswordListTests
{
    [Theory]
    [InlineData("password1234")]
    [InlineData("PASSWORD1234")]
    [InlineData("1q2w3e4r5t6y")]
    public void Contains_ListedPassword_ReturnsTrueCaseInsensitive(string password)
    {
        // Arrange
        EmbeddedCommonPasswordList sut = new EmbeddedCommonPasswordList();

        // Act
        bool result = sut.Contains(password);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Contains_UnlistedPassword_ReturnsFalse()
    {
        // Arrange
        EmbeddedCommonPasswordList sut = new EmbeddedCommonPasswordList();

        // Act
        bool result = sut.Contains("tr0ub4dor&3-horse-battery");

        // Assert
        result.Should().BeFalse();
    }
}
