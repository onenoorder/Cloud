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
using EpicCloud.Api.Grpc;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Org.BouncyCastle.Crypto.Digests;

namespace EpicCloud.IntegrationTests;

public sealed class EpicCloudFactory : WebApplicationFactory<Program>
{
    private readonly string _dataRoot = Path.Combine(Path.GetTempPath(), "epiccloud-it-" + Guid.NewGuid().ToString("N"));

    public EpicCloudFactory() => ApplySettingsAsEnvironment();

    public string FilesRoot => Path.Combine(_dataRoot, "files");

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Development");

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        DeleteDataRoot();
    }

    public GrpcChannel CreateGrpcChannel() =>
        GrpcChannel.ForAddress(Server.BaseAddress, new GrpcChannelOptions { HttpClient = CreateClient() });

    // Options are read while the builder is created, so settings must exist before the host is built.
    private void ApplySettingsAsEnvironment() =>
        Settings().ToList().ForEach(setting => Environment.SetEnvironmentVariable(setting.Key.Replace(":", "__"), setting.Value));

    private Dictionary<string, string?> Settings() => new()
    {
        ["Transport:RequireHttps"] = "false",
        ["Crypto:SecretPath"] = Path.Combine(_dataRoot, "no-secret"),
        ["Crypto:KeyFilePath"] = Path.Combine(_dataRoot, "keys", "master.key"),
        ["Crypto:Argon2:MemoryKiB"] = "1024",
        ["Crypto:Argon2:Iterations"] = "1",
        ["Persistence:DatabasePath"] = Path.Combine(_dataRoot, "db", "epiccloud.db"),
        ["Storage:RootPath"] = FilesRoot,
    };

    private void DeleteDataRoot()
    {
        SqliteConnectionPoolCleaner.ClearAll();
        if (Directory.Exists(_dataRoot))
        {
            Directory.Delete(_dataRoot, true);
        }
    }
}
