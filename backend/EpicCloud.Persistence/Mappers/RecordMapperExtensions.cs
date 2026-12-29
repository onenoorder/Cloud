using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Persistence.Mappers;

public static class RecordMapperExtensions
{
    public static TEntity? ToDomainOrNull<TRecord, TEntity>(this IRecordMapper<TRecord, TEntity> mapper, TRecord? record)
        where TRecord : class
        where TEntity : class =>
        record is null ? null : mapper.ToDomain(record);
}
