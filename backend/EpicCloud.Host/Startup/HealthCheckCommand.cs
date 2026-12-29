namespace EpicCloud.Host.Startup;

/// <summary>`EpicCloud.Host.dll --healthcheck`: probes the readiness endpoint and returns the process exit code (the runtime image has no curl).</summary>
public sealed class HealthCheckCommand(HttpClient client)
{
    public const string Flag = "--healthcheck";

    public const string DefaultUrl = "http://127.0.0.1:8080/health/ready";

    public static bool IsRequested(string[] args) => args.Contains(Flag);

    public async Task<int> RunAsync(Uri url, CancellationToken cancellationToken)
    {
        bool healthy = await IsHealthyAsync(url, cancellationToken);
        return healthy ? 0 : 1;
    }

    private async Task<bool> IsHealthyAsync(Uri url, CancellationToken cancellationToken)
    {
        bool healthy;
        try
        {
            using HttpResponseMessage response = await client.GetAsync(url, cancellationToken);
            healthy = response.IsSuccessStatusCode;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            healthy = false;
        }

        return healthy;
    }
}
