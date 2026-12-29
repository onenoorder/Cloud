using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;

namespace EpicCloud.Persistence.Tests;

public sealed class UtcTicksConverterTests
{
    [Fact]
    public void Convert_OffsetValue_RoundTripsSameInstantInUtc()
    {
        // Arrange
        UtcTicksConverter converter = new UtcTicksConverter();
        DateTimeOffset value = new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.FromHours(5));

        // Act
        DateTimeOffset restored = (DateTimeOffset)converter.ConvertFromProvider(converter.ConvertToProvider(value))!;

        // Assert
        (restored == value && restored.Offset == TimeSpan.Zero).Should().BeTrue();
    }
}
