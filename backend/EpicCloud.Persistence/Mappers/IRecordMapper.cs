using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Persistence.Mappers;

public interface IRecordMapper<TRecord, TEntity>
    where TRecord : class
{
    TEntity ToDomain(TRecord record);

    TRecord ToRecord(TEntity entity);

    /// <summary>Copies the mutable state of the entity onto an already tracked record.</summary>
    void CopyTo(TEntity entity, TRecord record);
}
