using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Contracts;

public class ContentHashTests
{
    [Fact]
    public void FromBytes_32Bytes_ReturnsLowercaseHex()
    {
        // Arrange
        byte[] bytes = Enumerable.Repeat((byte)0xAB, 32).ToArray();

        // Act
        ContentHash result = ContentHash.FromBytes(bytes);

        // Assert
        result.Hex.Should().Be(new string('a', 32).Replace("a", "ab"));
    }

    [Fact]
    public void FromBytes_WrongLength_ThrowsValidation()
    {
        // Arrange

        // Act
        Action act = () => ContentHash.FromBytes(new byte[5]);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void FromHex_ValidHex_ReturnsHash()
    {
        // Arrange

        // Act
        ContentHash result = ContentHash.FromHex(new string('F', 64));

        // Assert
        result.Hex.Should().Be(new string('f', 64));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz")]
    public void FromHex_InvalidHex_ThrowsValidation(string? hex)
    {
        // Arrange

        // Act
        Action act = () => ContentHash.FromHex(hex);

        // Assert
        act.Should().Throw<ValidationException>();
    }
}
