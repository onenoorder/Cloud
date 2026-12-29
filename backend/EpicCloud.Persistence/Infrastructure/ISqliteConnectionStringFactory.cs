using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Framework.Exceptions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace EpicCloud.Persistence.Infrastructure;

public interface ISqliteConnectionStringFactory
{
    /// <summary>Creates the connection string with foreign keys enabled and makes sure the database directory exists.</summary>
    string Create();
}
