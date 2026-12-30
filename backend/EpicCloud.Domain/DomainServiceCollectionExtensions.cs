using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Files;
using EpicCloud.Domain.Folders;
using EpicCloud.Domain.Passwords;
using EpicCloud.Domain.Rules;
using EpicCloud.Domain.Users;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EpicCloud.Domain;

public static class DomainServiceCollectionExtensions
{
    /// <summary>
    /// Registers the repositories and the password policy. Requires the gateways and <c>IClock</c>;
    /// <see cref="DomainOptions"/> defaults are used unless the host registered its own instance first.
    /// </summary>
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services.TryAddSingleton(new DomainOptions());
        services.AddPasswordPolicy().AddRules().AddFolderOperations().AddFileOperations();
        return services.AddScoped<IUserRepository, UserRepository>()
            .AddScoped<IFolderRepository, FolderRepository>()
            .AddScoped<IFileRepository, FileRepository>();
    }

    private static IServiceCollection AddPasswordPolicy(this IServiceCollection services) =>
        services.AddSingleton<ICommonPasswordList, EmbeddedCommonPasswordList>()
            .AddSingleton<IPasswordPolicy, PasswordPolicy>();

    private static IServiceCollection AddRules(this IServiceCollection services) =>
        services.AddScoped<OwnedResourceFinder>()
            .AddScoped<StorageLocationResolver>()
            .AddScoped<NameUniquenessSpecification>()
            .AddScoped<FolderSubtreeGuard>()
            .AddScoped<QuotaGuard>()
            .AddScoped<StorageApprovalGuard>()
            .AddScoped<FolderDepthGuard>()
            .AddScoped<DomainTransactionRunner>()
            .AddScoped<UserRegistrar>()
            .AddScoped<UserLister>()
            .AddScoped<StorageAccessSetter>()
            .AddScoped<QuotaSetter>()
            .AddScoped<UserDeleter>();

    private static IServiceCollection AddFolderOperations(this IServiceCollection services) =>
        services.AddScoped<FolderCreator>()
            .AddScoped<FolderRenamer>()
            .AddScoped<FolderMover>()
            .AddScoped<FolderDeleter>()
            .AddScoped<FolderPathWalker>()
            .AddScoped<FolderPathEnsurer>();

    private static IServiceCollection AddFileOperations(this IServiceCollection services) =>
        services.AddScoped<UploadDiscarder>()
            .AddScoped<UploadExpiryGuard>()
            .AddScoped<UploadIntegrityVerifier>()
            .AddScoped<UploadStarter>()
            .AddScoped<ChunkAppender>()
            .AddScoped<UploadCommitter>()
            .AddScoped<UploadCompleter>()
            .AddScoped<FileDownloader>()
            .AddScoped<FileRenamer>()
            .AddScoped<FileMover>()
            .AddScoped<FileDeleter>();
}
