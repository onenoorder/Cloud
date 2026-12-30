using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace EpicCloud.Persistence.Gateways;

public sealed class SessionGateway(EpicCloudDbContext context, IDatabaseGuard guard, IRecordMapper<UploadSessionRecord, UploadSession> mapper)
    : RecordGatewayBase<UploadSessionRecord, UploadSession>(context, guard, mapper), ISessionGateway
{
    public Task AddAsync(UploadSession session, CancellationToken cancellationToken) => AddRecordAsync(session, cancellationToken);

    public Task<UploadSession?> FindAsync(Guid ownerId, Guid sessionId, CancellationToken cancellationToken) =>
        FindOneAsync(session => session.OwnerId == ownerId && session.Id == sessionId, cancellationToken);

    public Task UpdateAsync(UploadSession session, CancellationToken cancellationToken) =>
        UpdateRecordAsync(session, record => record.OwnerId == session.OwnerId && record.Id == session.Id, cancellationToken);

    public Task DeleteAsync(Guid ownerId, Guid sessionId, CancellationToken cancellationToken) =>
        DeleteWhereAsync(session => session.OwnerId == ownerId && session.Id == sessionId, cancellationToken);

    public Task<IReadOnlyList<Guid>> ListIdsByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        RunAsync<IReadOnlyList<Guid>>(async () => await Records.Where(session => session.OwnerId == ownerId).Select(session => session.Id).ToListAsync(cancellationToken));
}
