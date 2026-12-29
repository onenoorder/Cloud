using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Contracts;

public class UserNameTests
{
    [Fact]
    public void Create_ValidName_KeepsValueAndNormalizesToLowercase()
    {
        // Arrange

        // Act
        UserName result = UserName.Create("Alice_01");

        // Assert
        result.Should().BeEquivalentTo(new { Value = "Alice_01", Normalized = "alice_01" });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("ab")]
    [InlineData("has space")]
    [InlineData("name@host")]
    public void Create_InvalidName_ThrowsValidation(string? name)
    {
        // Arrange

        // Act
        Action act = () => UserName.Create(name);

        // Assert
        act.Should().Throw<ValidationException>();
    }
}
