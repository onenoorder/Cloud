using EpicCloud.Services.Admin;

namespace EpicCloud.Host.Startup;

/// <summary>`EpicCloud.Host.dll --reset-admin-password`: resets the admin password to the default and forces a change.</summary>
public sealed class ResetAdminPasswordCommand(IServiceProvider services)
{
    public const string Flag = "--reset-admin-password";

    public static bool IsRequested(string[] args) => args.Contains(Flag);

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IAdminPasswordResetter>().ResetAsync(cancellationToken);
        return 0;
    }
}
