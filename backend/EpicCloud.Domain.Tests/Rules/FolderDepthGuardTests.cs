using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Rules;

public class FolderDepthGuardTests
{
    private readonly FolderDepthGuard sut = new(new DomainOptions { MaxFolderDepth = 4 });

    [Theory]
    [InlineData(0, 4)]
    [InlineData(2, 2)]
    [InlineData(3, 1)]
    public void EnsureWithin_DepthAtLimit_DoesNotThrow(int parentDepth, int segments)
    {
        // Arrange
        StorageLocation parent = new(Guid.NewGuid(), Enumerable.Repeat("p", parentDepth).ToList());
        FolderPath path = FolderPath.Create(Enumerable.Repeat("s", segments).ToList(), 32);

        // Act
        Action act = () => sut.EnsureWithin(parent, path);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureWithin_DepthAboveLimit_ThrowsValidation()
    {
        // Arrange
        StorageLocation parent = new(Guid.NewGuid(), ["p", "q", "r"]);
        FolderPath path = FolderPath.Create(["a", "b"], 32);

        // Act
        Action act = () => sut.EnsureWithin(parent, path);

        // Assert
        act.Should().Throw<ValidationException>();
    }
}
