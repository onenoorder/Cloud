using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EpicCloud.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration) =>
        services
            .Configure<PersistenceOptions>(configuration.GetSection(PersistenceOptions.SectionName))
            .AddSingleton<ISqliteConnectionStringFactory, SqliteConnectionStringFactory>()
            .AddDbContext<EpicCloudDbContext>(ConfigureSqlite)
            .AddMappers()
            .AddGateways();

    private static void ConfigureSqlite(IServiceProvider provider, DbContextOptionsBuilder builder) =>
        builder.UseSqlite(provider.GetRequiredService<ISqliteConnectionStringFactory>().Create());

    private static IServiceCollection AddMappers(this IServiceCollection services) =>
        services
            .AddSingleton<IRecordMapper<UserRecord, User>, UserMapper>()
            .AddSingleton<IRecordMapper<FolderRecord, Folder>, FolderMapper>()
            .AddSingleton<IRecordMapper<FileRecord, FileItem>, FileMapper>()
            .AddSingleton<IRecordMapper<UploadSessionRecord, UploadSession>, UploadSessionMapper>()
            .AddSingleton<IRecordMapper<RefreshTokenRecord, RefreshToken>, RefreshTokenMapper>();

    private static IServiceCollection AddGateways(this IServiceCollection services) =>
        services
            .AddScoped<IDatabaseGuard, DatabaseGuard>()
            .AddScoped<IUserGateway, UserGateway>()
            .AddScoped<IRefreshTokenGateway, RefreshTokenGateway>()
            .AddScoped<IFolderGateway, FolderGateway>()
            .AddScoped<IFileGateway, FileGateway>()
            .AddScoped<ISessionGateway, SessionGateway>()
            .AddScoped<ITransactionGateway, TransactionGateway>()
            .AddScoped<IDatabaseMigrator, DatabaseMigrator>();
}
