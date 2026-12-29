using Microsoft.Extensions.Hosting;

namespace EpicCloud.Storage;

/// <summary>Creates the storage root (and upload directory) on startup.</summary>
public sealed class StorageRootInitializer(SafePathResolver paths, StorageExceptionTranslator translator) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => translator.Run(CreateDirectories);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private void CreateDirectories()
    {
        Directory.CreateDirectory(paths.RootPath);
        Directory.CreateDirectory(paths.UploadsDirectory);
    }
}
