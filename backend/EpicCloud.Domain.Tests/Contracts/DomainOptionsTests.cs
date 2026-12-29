using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Contracts;

public class DomainOptionsTests
{
    [Fact]
    public void Constructor_Defaults_HaveDocumentedValues()
    {
        // Arrange

        // Act
        DomainOptions result = new DomainOptions();

        // Assert
        result.Should().BeEquivalentTo(new
        {
            DefaultQuotaBytes = 10L * 1024 * 1024 * 1024,
            ChunkSizeBytes = 8 * 1024 * 1024,
            UploadSessionLifetime = TimeSpan.FromHours(24),
            RefreshTokenLifetime = TimeSpan.FromDays(30),
        });
    }
}
