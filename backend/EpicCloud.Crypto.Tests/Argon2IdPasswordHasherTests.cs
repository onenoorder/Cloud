using Microsoft.Extensions.Options;

namespace EpicCloud.Crypto.Tests;

public sealed class Argon2IdPasswordHasherTests
{
    private static Argon2IdPasswordHasher CreateHasher() => new(
        Options.Create(new CryptoOptions { Argon2 = new Argon2Options { MemoryKiB = 64, Iterations = 1 } }),
        new Argon2Deriver());

    [Fact]
    public void Verify_CorrectPassword_ReturnsTrue()
    {
        // Arrange
        Argon2IdPasswordHasher hasher = CreateHasher();
        string hash = hasher.Hash("correct horse");

        // Act
        bool result = hasher.Verify("correct horse", hash);

        // Assert
        result.Should().BeTrue();
        hash.Should().StartWith("$argon2id$v=19$m=64,t=1,p=1$");
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        // Arrange
        Argon2IdPasswordHasher hasher = CreateHasher();
        string hash = hasher.Hash("correct horse");

        // Act
        bool result = hasher.Verify("battery staple", hash);

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("plaintext")]
    [InlineData("$argon2id$v=19$m=64,t=1,p=1$@@$@@")]
    [InlineData("$argon2id$v=19$m=64,t=1,p=1$AAAAA$AAAAA")]
    [InlineData("$argon2id$v=19$m=0,t=0,p=0$AAAAAAAA$AAAAAAAA")]
    public void Verify_MalformedHash_ReturnsFalse(string hash)
    {
        // Arrange
        Argon2IdPasswordHasher hasher = CreateHasher();

        // Act
        bool result = hasher.Verify("password", hash);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Hash_SamePasswordTwice_ProducesDifferentSalts()
    {
        // Arrange
        Argon2IdPasswordHasher hasher = CreateHasher();

        // Act
        string first = hasher.Hash("password");
        string second = hasher.Hash("password");

        // Assert
        first.Should().NotBe(second);
    }
}
