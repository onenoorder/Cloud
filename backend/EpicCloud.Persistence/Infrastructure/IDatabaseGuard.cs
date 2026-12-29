using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Framework.Exceptions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EpicCloud.Persistence.Infrastructure;

/// <summary>Runs database work and rethrows EF Core / SQLite failures as <see cref="EpicCloudException"/> types.</summary>
public interface IDatabaseGuard
{
    Task<T> ExecuteAsync<T>(Func<Task<T>> action);

    Task ExecuteAsync(Func<Task> action);
}
