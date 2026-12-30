using EpicCloud.Domain.Contracts.Gateways;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace EpicCloud.Storage;

public static class StorageServiceCollectionExtensions
{
    /// <summary>Registers the file storage gateway; requires an IContentHasher registration (Crypto).</summary>
    public static IServiceCollection AddStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        AddCollaborators(services);
        services.TryAddSingleton<IFileStorageGateway, FileStorageGateway>();
        services.AddHostedService<StorageRootInitializer>();
        return services;
    }

    private static void AddCollaborators(IServiceCollection services)
    {
        services.TryAddSingleton<PathContainment>();
        services.TryAddSingleton<ReparsePointGuard>();
        services.TryAddSingleton<SafePathResolver>();
        services.TryAddSingleton<FileSystemGuard>();
        AddOperations(services);
    }

    private static void AddOperations(IServiceCollection services)
    {
        services.TryAddSingleton<ReadStreamOpener>();
        services.TryAddSingleton<StorageExceptionTranslator>();
        services.TryAddSingleton<UploadPartStore>();
        services.TryAddSingleton<UserRootRemover>();
        services.TryAddSingleton<FileOperations>();
        services.TryAddSingleton<FolderOperations>();
    }
}
