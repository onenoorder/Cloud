using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Contracts;

public class FolderPathTests
{
    [Fact]
    public void Create_ValidSegments_KeepsOrderAndNames()
    {
        // Arrange
        string[] segments = ["Holiday", "2026", "Beach"];

        // Act
        FolderPath result = FolderPath.Create(segments, 32);

        // Assert
        result.Segments.Select(segment => segment.Value).Should().Equal(segments);
    }

    [Theory]
    [InlineData(0, 32)]
    [InlineData(33, 32)]
    [InlineData(4, 3)]
    public void Create_SegmentCountOutOfRange_ThrowsValidation(int count, int max)
    {
        // Arrange
        List<string> segments = Enumerable.Repeat("a", count).ToList();

        // Act
        Func<FolderPath> act = () => FolderPath.Create(segments, max);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void Create_MaximumSegmentCount_IsAccepted()
    {
        // Arrange
        List<string> segments = Enumerable.Repeat("a", 32).ToList();

        // Act
        FolderPath result = FolderPath.Create(segments, 32);

        // Assert
        result.Segments.Should().HaveCount(32);
    }

    [Theory]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("%2e%2e")]
    [InlineData("%2E%2E")]
    [InlineData("a%2fb")]
    [InlineData("")]
    [InlineData("CON")]
    public void Create_InvalidSegment_ThrowsValidation(string segment)
    {
        // Arrange
        string[] segments = ["ok", segment];

        // Act
        Func<FolderPath> act = () => FolderPath.Create(segments, 32);

        // Assert
        act.Should().Throw<ValidationException>();
    }
}
