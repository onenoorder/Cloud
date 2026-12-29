using EpicCloud.Framework.Exceptions;
using EpicCloud.IntegrationTests.Factories;
using EpicCloud.IntegrationTests.Support;

namespace EpicCloud.IntegrationTests.Hardening;

[Collection(IntegrationCollection.Name)]
public sealed class MasterKeyStartupTests
{
    [Fact]
    public void Startup_InvalidMasterKeySecret_FailsWithoutLeakingTheSecret()
    {
        // Arrange
        using InvalidMasterKeyFactory factory = new();

        // Act
        Action start = () => _ = factory.Server;

        // Assert
        Exception thrown = start.Should().Throw<Exception>().Which;
        thrown.ToString().Should().NotContain(InvalidMasterKeyFactory.SecretContent);
        Flatten(thrown).Should().Contain(exception => exception is CryptoException);
    }

    [Fact]
    public void Startup_NoMasterKeySecret_GeneratesAndPersistsKey()
    {
        // Arrange
        using EpicCloudFactory factory = new();

        // Act
        _ = factory.Server;

        // Assert
        Convert.FromBase64String(File.ReadAllText(factory.KeyFilePath).Trim()).Should().HaveCount(32);
    }

    private static List<Exception> Flatten(Exception exception)
    {
        List<Exception> chain = [exception];
        for (Exception? inner = exception.InnerException; inner is not null; inner = inner.InnerException)
        {
            chain.Add(inner);
        }

        return chain;
    }
}
