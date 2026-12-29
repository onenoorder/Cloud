using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using Microsoft.EntityFrameworkCore;

namespace EpicCloud.Persistence.Infrastructure;

public sealed class DatabaseMigrator(EpicCloudDbContext context, IDatabaseGuard guard) : IDatabaseMigrator
{
    public Task MigrateAsync(CancellationToken cancellationToken) =>
        guard.ExecuteAsync(() => context.Database.MigrateAsync(cancellationToken));
}
