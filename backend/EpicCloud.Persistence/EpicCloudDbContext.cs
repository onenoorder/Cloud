using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using Microsoft.EntityFrameworkCore;

namespace EpicCloud.Persistence;

public sealed class EpicCloudDbContext(DbContextOptions<EpicCloudDbContext> options) : DbContext(options)
{
    public DbSet<UserRecord> Users => Set<UserRecord>();

    public DbSet<FolderRecord> Folders => Set<FolderRecord>();

    public DbSet<FileRecord> Files => Set<FileRecord>();

    public DbSet<UploadSessionRecord> UploadSessions => Set<UploadSessionRecord>();

    public DbSet<RefreshTokenRecord> RefreshTokens => Set<RefreshTokenRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EpicCloudDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcTicksConverter>();
}
