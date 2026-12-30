using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Api;
using EpicCloud.Framework.Security;
using EpicCloud.Host.Health;
using EpicCloud.Host.Security;
using EpicCloud.Persistence;
using EpicCloud.Services.Admin;

namespace EpicCloud.Host;

public static class HostPipeline
{
    public static WebApplication UseEpicCloud(this WebApplication app)
    {
        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseMiddleware<RequireHttpsMiddleware>();
        app.UseGrpcWeb(new GrpcWebOptions { DefaultEnabled = true });
        app.MapApi();
        return app.MapEpicCloudHealth().MapDevelopmentTools();
    }

    public static async Task PrepareAsync(this WebApplication app, CancellationToken cancellationToken = default)
    {
        app.Services.GetRequiredService<IMasterKeyProvider>().GetMasterKey();
        await app.MigrateDatabaseAsync(cancellationToken);
        await app.SeedAdminAsync(cancellationToken);
        app.WarnWhenTransportIsInsecure();
    }

    private static WebApplication MapDevelopmentTools(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapGrpcReflectionService();
        }

        return app;
    }

    public static async Task MigrateDatabaseAsync(this WebApplication app, CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IDatabaseMigrator>().MigrateAsync(cancellationToken);
    }

    private static async Task SeedAdminAsync(this WebApplication app, CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IAdminSeeder>().SeedAsync(cancellationToken);
    }

    private static void WarnWhenTransportIsInsecure(this WebApplication app)
    {
        if (!app.Services.GetRequiredService<TransportOptions>().RequireHttps)
        {
            app.Logger.LogWarning("Transport:RequireHttps is false. Use this only for local development.");
        }
    }
}
