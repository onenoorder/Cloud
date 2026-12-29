using EpicCloud.Storage;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace EpicCloud.Host.Health;

/// <summary>Ready when the storage root accepts a (immediately removed) probe file.</summary>
public sealed class StorageWritableHealthCheck(IOptions<StorageOptions> options) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(IsWritable(options.Value.RootPath) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("The storage root is not writable."));

    private static bool IsWritable(string root)
    {
        bool writable;
        try
        {
            WriteAndRemoveProbe(root);
            writable = true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            writable = false;
        }

        return writable;
    }

    private static void WriteAndRemoveProbe(string root)
    {
        string probe = Path.Combine(root, ".health-" + Guid.NewGuid().ToString("N"));
        File.WriteAllBytes(probe, []);
        File.Delete(probe);
    }
}
