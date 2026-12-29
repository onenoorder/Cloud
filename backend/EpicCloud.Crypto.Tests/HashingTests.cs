using System.Text;

namespace EpicCloud.Crypto.Tests;

public sealed class HashingTests
{
    [Fact]
    public void Derive_KnownInput_MatchesReferenceHkdfSha3512()
    {
        // Arrange
        HkdfSha3KeyDeriver deriver = new HkdfSha3KeyDeriver();
        byte[] masterKey = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();

        // Act
        byte[] key = deriver.Derive(masterKey, "token");

        // Assert
        Convert.ToHexStringLower(key).Should().Be(
            "404a6b2be21a766b68555e7a16c7dc687ecad8174573014203f2c4d0f2bdda63d883a1b44937584506e6f5329b068877e8cffba9a2adfe40477c4b4c0fc1e46c");
    }

    [Fact]
    public void Derive_DifferentInfo_ProducesDifferentKeys()
    {
        // Arrange
        HkdfSha3KeyDeriver deriver = new HkdfSha3KeyDeriver();
        byte[] masterKey = new byte[32];

        // Act
        byte[] token = deriver.Derive(masterKey, "token");
        byte[] other = deriver.Derive(masterKey, "other");

        // Assert
        token.Should().NotEqual(other);
    }

    [Theory]
    [InlineData("", "a7ffc6f8bf1ed76651c14756a061d662f580ff4de43b49fa82d80a4b80f8434a")]
    [InlineData("abc", "3a985da74fe225b2045c172d6bd390bd855f086e3e9d525b46bfe24511431532")]
    public void Sha3_256_KnownVector_ReturnsExpectedDigest(string input, string expected)
    {
        // Arrange
        Sha3ContentHasher hasher = new Sha3ContentHasher();

        // Act
        byte[] hash = hasher.Sha3_256(Encoding.UTF8.GetBytes(input));

        // Assert
        Convert.ToHexStringLower(hash).Should().Be(expected);
    }

    [Fact]
    public async Task Sha3_256Async_Stream_MatchesSpanVersion()
    {
        // Arrange
        Sha3ContentHasher hasher = new Sha3ContentHasher();
        byte[] data = Enumerable.Range(0, 200_000).Select(i => (byte)i).ToArray();

        // Act
        byte[] streamed = await hasher.Sha3_256Async(new MemoryStream(data), CancellationToken.None);

        // Assert
        streamed.Should().Equal(hasher.Sha3_256(data));
    }
}
