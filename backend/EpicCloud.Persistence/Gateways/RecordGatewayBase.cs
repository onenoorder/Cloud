using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace EpicCloud.Persistence.Gateways;

/// <summary>Shared record access; every operation saves on its own so it works with and without an open transaction.</summary>
public abstract class RecordGatewayBase<TRecord, TEntity>(EpicCloudDbContext context, IDatabaseGuard guard, IRecordMapper<TRecord, TEntity> mapper)
    where TRecord : class
    where TEntity : class
{
    protected IQueryable<TRecord> Records => context.Set<TRecord>();

    protected EpicCloudDbContext Context => context;

    protected IRecordMapper<TRecord, TEntity> Mapper => mapper;

    protected Task AddRecordAsync(TEntity entity, CancellationToken cancellationToken) =>
        guard.ExecuteAsync(async () =>
        {
            context.Set<TRecord>().Add(mapper.ToRecord(entity));
            await context.SaveChangesAsync(cancellationToken);
        });

    protected Task UpdateRecordAsync(TEntity entity, Expression<Func<TRecord, bool>> match, CancellationToken cancellationToken) =>
        guard.ExecuteAsync(async () =>
        {
            mapper.CopyTo(entity, await RequireTrackedAsync(match, cancellationToken));
            await context.SaveChangesAsync(cancellationToken);
        });

    protected Task<TEntity?> FindOneAsync(Expression<Func<TRecord, bool>> match, CancellationToken cancellationToken) =>
        guard.ExecuteAsync(async () => mapper.ToDomainOrNull(await Records.AsNoTracking().FirstOrDefaultAsync(match, cancellationToken)));

    protected Task<IReadOnlyList<TEntity>> ListAsync(IQueryable<TRecord> query, CancellationToken cancellationToken) =>
        guard.ExecuteAsync<IReadOnlyList<TEntity>>(async () => (await query.AsNoTracking().ToListAsync(cancellationToken)).Select(mapper.ToDomain).ToList());

    protected Task<bool> AnyAsync(Expression<Func<TRecord, bool>> match, CancellationToken cancellationToken) =>
        guard.ExecuteAsync(() => Records.AnyAsync(match, cancellationToken));

    protected Task DeleteWhereAsync(Expression<Func<TRecord, bool>> match, CancellationToken cancellationToken) =>
        guard.ExecuteAsync(async () =>
        {
            await Records.Where(match).ExecuteDeleteAsync(cancellationToken);
            context.ChangeTracker.Clear();
        });

    protected Task<T> RunAsync<T>(Func<Task<T>> action) => guard.ExecuteAsync(action);

    private async Task<TRecord> RequireTrackedAsync(Expression<Func<TRecord, bool>> match, CancellationToken cancellationToken) =>
        await Records.FirstOrDefaultAsync(match, cancellationToken) ?? throw new EpicCloud.Framework.Exceptions.NotFoundException("The resource was not found.");
}
