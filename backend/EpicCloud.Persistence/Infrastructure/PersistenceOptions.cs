using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Framework.Exceptions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace EpicCloud.Persistence.Infrastructure;

public sealed class PersistenceOptions
{
    public const string SectionName = "Persistence";

    public string DatabasePath { get; set; } = "/data/db/epiccloud.db";
}
