using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Contracts;

public class ItemNameTests
{
    [Fact]
    public void Create_ValidName_KeepsValueAndNormalizesToLowercase()
    {
        // Arrange

        // Act
        ItemName result = ItemName.Create("My Report.PDF");

        // Assert
        result.Should().BeEquivalentTo(new { Value = "My Report.PDF", Normalized = "my report.pdf" });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("a:b")]
    [InlineData("a*b")]
    [InlineData("a?b")]
    [InlineData("a\"b")]
    [InlineData("a<b")]
    [InlineData("a>b")]
    [InlineData("a|b")]
    [InlineData("a\tb")]
    [InlineData("name ")]
    [InlineData("name.")]
    [InlineData("CON")]
    [InlineData("nul.txt")]
    [InlineData("LPT1.log")]
    public void Create_InvalidName_ThrowsValidation(string? name)
    {
        // Arrange

        // Act
        Action act = () => ItemName.Create(name);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void Create_NameLongerThanLimit_ThrowsValidation()
    {
        // Arrange
        string name = new string('a', ItemName.MaxLength + 1);

        // Act
        Action act = () => ItemName.Create(name);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void Create_NameWithMaximumLength_ReturnsName()
    {
        // Arrange
        string name = new string('a', ItemName.MaxLength);

        // Act
        ItemName result = ItemName.Create(name);

        // Assert
        result.Value.Should().Be(name);
    }
}
