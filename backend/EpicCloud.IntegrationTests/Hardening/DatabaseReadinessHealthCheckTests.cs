using EpicCloud.Host.Health;
using EpicCloud.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EpicCloud.IntegrationTests.Hardening;

public sealed class DatabaseReadinessHealthCheckTests
{
    [Fact]
    public async Task Check_DatabaseFileMissing_ReturnsUnhealthy()
    {
        // Arrange
        string missing = Path.Combine(Path.GetTempPath(), "epiccloud-missing-" + Guid.NewGuid().ToString("N"), "x.db");
        DbContextOptions<EpicCloudDbContext> options = new DbContextOptionsBuilder<EpicCloudDbContext>().UseSqlite($"Data Source={missing};Mode=ReadOnly").Options;
        using EpicCloudDbContext context = new(options);
        DatabaseReadinessHealthCheck check = new(context);

        // Act
        HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext());

        // Assert
        result.Status.Should().Be(HealthStatus.Unhealthy);
    }
}
