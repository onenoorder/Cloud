using EpicCloud.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EpicCloud.Host.Health;

/// <summary>Ready when the database can be opened and answers a trivial query.</summary>
public sealed class DatabaseReadinessHealthCheck(EpicCloudDbContext context) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext healthContext, CancellationToken cancellationToken = default)
    {
        bool reachable = await context.Database.CanConnectAsync(cancellationToken);
        return reachable ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("The database is not reachable.");
    }
}
