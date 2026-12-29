using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Contracts;

public class FileSizeTests
{
    [Fact]
    public void Create_NonNegative_ReturnsSize()
    {
        // Arrange

        // Act
        FileSize result = FileSize.Create(0);

        // Assert
        result.Bytes.Should().Be(0);
    }

    [Fact]
    public void Create_Negative_ThrowsValidation()
    {
        // Arrange

        // Act
        Action act = () => FileSize.Create(-1);

        // Assert
        act.Should().Throw<ValidationException>();
    }
}
