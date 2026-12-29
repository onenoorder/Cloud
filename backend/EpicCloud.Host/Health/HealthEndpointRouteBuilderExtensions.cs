using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace EpicCloud.Host.Health;

public static class HealthEndpointRouteBuilderExtensions
{
    public const string LivenessPath = "/health";

    public const string ReadinessPath = "/health/ready";

    /// <summary>Maps /health (process is up, no checks) and /health/ready (database + storage).</summary>
    public static WebApplication MapEpicCloudHealth(this WebApplication endpoints)
    {
        endpoints.MapHealthChecks(LivenessPath, new HealthCheckOptions { Predicate = _ => false });
        endpoints.MapHealthChecks(ReadinessPath, new HealthCheckOptions { Predicate = check => check.Tags.Contains(HealthServiceCollectionExtensions.ReadyTag) });
        return endpoints;
    }
}
