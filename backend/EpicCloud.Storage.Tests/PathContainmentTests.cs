using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Storage.Tests;

public sealed class PathContainmentTests
{
    private readonly PathContainment _containment = new();

    [Theory]
    [InlineData("/data/files", "/data/files2/x", false)]
    [InlineData("/data/files", "/data/files/x", true)]
    [InlineData("/data/files", "/data/files", true)]
    [InlineData("/data/files/", "/data/files/x/y", true)]
    [InlineData("/data/files", "/data", false)]
    public void IsInsideOrEqual_Paths_ComparesWithTrailingSeparator(string root, string path, bool expected)
    {
        // Arrange
        string fullRoot = Path.GetFullPath(root);
        string fullPath = Path.GetFullPath(path);

        // Act
        bool result = _containment.IsInsideOrEqual(fullRoot, fullPath);

        // Assert
        result.Should().Be(expected);
    }
}
