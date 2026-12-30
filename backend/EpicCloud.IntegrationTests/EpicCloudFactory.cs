using Grpc.Net.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EpicCloud.IntegrationTests;

/// <summary>
/// Runs the real Host against a temp data directory. Settings travel as environment variables because options are read
/// while the builder is created; the previous values are restored on dispose. Test classes run serially (one xunit collection).
/// </summary>
public class EpicCloudFactory : WebApplicationFactory<Program>
{
    private readonly string _dataRoot = Path.Combine(Path.GetTempPath(), "epiccloud-it-" + Guid.NewGuid().ToString("N"));
    private readonly Dictionary<string, string?> _previousEnvironment = [];

    public EpicCloudFactory() : this(new Dictionary<string, string?>())
    {
    }

    protected EpicCloudFactory(IReadOnlyDictionary<string, string?> overrides, string? masterKeySecret = null)
    {
        WriteSecret(masterKeySecret);
        ApplySettingsAsEnvironment(overrides);
    }

    public string FilesRoot => Path.Combine(_dataRoot, "files");

    public string KeyFilePath => Path.Combine(_dataRoot, "keys", "master.key");

    private string SecretPath => Path.Combine(_dataRoot, "no-secret");

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Development");

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        RestoreEnvironment();
        DeleteDataRoot();
    }

    /// <summary>The host name becomes the Host header of every call; "localhost" counts as a local request.</summary>
    public GrpcChannel CreateGrpcChannel(string host = "localhost") =>
        GrpcChannel.ForAddress($"http://{host}", new GrpcChannelOptions { HttpClient = CreateClient() });

    private void WriteSecret(string? content)
    {
        if (content is not null)
        {
            Directory.CreateDirectory(_dataRoot);
            File.WriteAllText(SecretPath, content);
        }
    }

    private void ApplySettingsAsEnvironment(IReadOnlyDictionary<string, string?> overrides) =>
        Settings(overrides).ToList().ForEach(setting => SetEnvironment(setting.Key.Replace(":", "__"), setting.Value));

    private void SetEnvironment(string name, string? value)
    {
        _previousEnvironment.TryAdd(name, Environment.GetEnvironmentVariable(name));
        Environment.SetEnvironmentVariable(name, value);
    }

    private void RestoreEnvironment() =>
        _previousEnvironment.ToList().ForEach(entry => Environment.SetEnvironmentVariable(entry.Key, entry.Value));

    private Dictionary<string, string?> Settings(IReadOnlyDictionary<string, string?> overrides)
    {
        Dictionary<string, string?> settings = new()
        {
            ["Transport:RequireHttps"] = "false",
            ["Api:RateLimit:AdminCalls"] = "100000",
            ["Crypto:SecretPath"] = SecretPath,
            ["Crypto:KeyFilePath"] = KeyFilePath,
            ["Crypto:Argon2:MemoryKiB"] = "1024",
            ["Crypto:Argon2:Iterations"] = "1",
            ["Persistence:DatabasePath"] = Path.Combine(_dataRoot, "db", "epiccloud.db"),
            ["Storage:RootPath"] = FilesRoot,
        };
        overrides.ToList().ForEach(entry => settings[entry.Key] = entry.Value);
        return settings;
    }

    private void DeleteDataRoot()
    {
        SqliteConnectionPoolCleaner.ClearAll();
        if (Directory.Exists(_dataRoot))
        {
            Directory.Delete(_dataRoot, true);
        }
    }
}
