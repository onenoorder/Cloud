using EpicCloud.Framework.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EpicCloud.Crypto.Tests;

public sealed class MasterKeyProviderTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    private static string KeyText(byte fill) => Convert.ToBase64String(Enumerable.Repeat(fill, 32).ToArray());

    private MasterKeyProvider CreateProvider(ILogger<MasterKeyProvider>? logger = null) => new(
        Options.Create(new CryptoOptions { SecretPath = _dir.File("secret"), KeyFilePath = _dir.File("keys/master.key") }),
        new MasterKeyFile(), new MasterKeyCodec(), logger ?? NullLogger<MasterKeyProvider>.Instance);

    [Fact]
    public void GetMasterKey_SecretAndStoredKeyPresent_ReturnsSecret()
    {
        // Arrange
        File.WriteAllText(_dir.File("secret"), KeyText(1));
        Directory.CreateDirectory(_dir.File("keys"));
        File.WriteAllText(_dir.File("keys/master.key"), KeyText(2));
        MasterKeyProvider provider = CreateProvider();

        // Act
        byte[] key = provider.GetMasterKey();

        // Assert
        key.Should().Equal(Enumerable.Repeat((byte)1, 32));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n")]
    public void GetMasterKey_BlankSecret_UsesStoredKey(string secret)
    {
        // Arrange
        File.WriteAllText(_dir.File("secret"), secret);
        Directory.CreateDirectory(_dir.File("keys"));
        File.WriteAllText(_dir.File("keys/master.key"), KeyText(2) + "\n");
        MasterKeyProvider provider = CreateProvider();

        // Act
        byte[] key = provider.GetMasterKey();

        // Assert
        key.Should().Equal(Enumerable.Repeat((byte)2, 32));
    }

    [Fact]
    public void GetMasterKey_NothingConfigured_GeneratesPersistsAndIsStableAcrossInstances()
    {
        // Arrange
        MasterKeyProvider first = CreateProvider();

        // Act
        byte[] generated = first.GetMasterKey();
        byte[] reloaded = CreateProvider().GetMasterKey();

        // Assert
        generated.Should().HaveCount(32).And.Equal(reloaded);
        File.ReadAllText(_dir.File("keys/master.key")).Should().Be(Convert.ToBase64String(generated));
    }

    [Fact]
    public void GetMasterKey_NothingConfigured_LogsWarningWithoutKey()
    {
        // Arrange
        ILogger<MasterKeyProvider> logger = Substitute.For<ILogger<MasterKeyProvider>>();
        logger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);
        MasterKeyProvider provider = CreateProvider(logger);

        // Act
        byte[] key = provider.GetMasterKey();

        // Assert
        logger.ReceivedCalls().Should().ContainSingle(c => c.GetArguments()[0]!.Equals(LogLevel.Warning))
            .Which.GetArguments()[2]!.ToString().Should().NotContain(Convert.ToBase64String(key));
    }

    [Fact]
    public void GetMasterKey_CalledTwice_ReturnsCachedKeyAsCopy()
    {
        // Arrange
        MasterKeyProvider provider = CreateProvider();
        byte[] first = provider.GetMasterKey();

        // Act
        first[0] ^= 0xFF;
        byte[] second = provider.GetMasterKey();

        // Assert
        second[0].Should().NotBe(first[0]);
    }

    [Theory]
    [InlineData("not base64!!")]
    [InlineData("AAAA")]
    public void GetMasterKey_InvalidSecret_ThrowsCryptoExceptionWithoutFallback(string secret)
    {
        // Arrange
        File.WriteAllText(_dir.File("secret"), secret);
        MasterKeyProvider provider = CreateProvider();

        // Act
        Func<byte[]> act = provider.GetMasterKey;

        // Assert
        act.Should().Throw<CryptoException>();
        File.Exists(_dir.File("keys/master.key")).Should().BeFalse();
    }

    [Fact]
    public void GetMasterKey_InvalidStoredKey_ThrowsCryptoExceptionAndKeepsFile()
    {
        // Arrange
        Directory.CreateDirectory(_dir.File("keys"));
        File.WriteAllText(_dir.File("keys/master.key"), "AAAA");
        MasterKeyProvider provider = CreateProvider();

        // Act
        Func<byte[]> act = provider.GetMasterKey;

        // Assert
        act.Should().Throw<CryptoException>();
        File.ReadAllText(_dir.File("keys/master.key")).Should().Be("AAAA");
    }

    [Fact]
    public void GetMasterKey_KeyFileCannotBeWritten_ThrowsCryptoExceptionWithInner()
    {
        // Arrange
        File.WriteAllText(_dir.File("keys"), "blocks the key directory");
        MasterKeyProvider provider = CreateProvider();

        // Act
        Func<byte[]> act = provider.GetMasterKey;

        // Assert
        act.Should().Throw<CryptoException>().Which.InnerException.Should().NotBeNull();
    }
}
