namespace EpicCloud.Host.Startup;

public static class HostEntryPoint
{
    private static readonly TimeSpan HealthCheckTimeout = TimeSpan.FromSeconds(5);

    public static Task<int> RunAsync(string[] args) =>
        HealthCheckCommand.IsRequested(args) ? RunHealthCheckAsync() : RunServerAsync(args);

    private static async Task<int> RunHealthCheckAsync()
    {
        using HttpClient client = new() { Timeout = HealthCheckTimeout };
        return await new HealthCheckCommand(client).RunAsync(new Uri(HealthCheckCommand.DefaultUrl), CancellationToken.None);
    }

    private static async Task<int> RunServerAsync(string[] args)
    {
        WebApplication app = WebApplication.CreateBuilder(args).AddEpicCloud().Build().UseEpicCloud();
        await app.PrepareAsync();
        await app.RunAsync();
        return 0;
    }
}
