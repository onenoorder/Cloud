namespace EpicCloud.Host.Health;

public static class HealthServiceCollectionExtensions
{
    public const string ReadyTag = "ready";

    /// <summary>Registers the readiness checks (database, storage); liveness runs no checks.</summary>
    public static IServiceCollection AddEpicCloudHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<DatabaseReadinessHealthCheck>("database", tags: [ReadyTag])
            .AddCheck<StorageWritableHealthCheck>("storage", tags: [ReadyTag]);
        return services;
    }
}
