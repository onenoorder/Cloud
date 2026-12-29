using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EpicCloud.Persistence.Infrastructure;

/// <summary>Used by <c>dotnet ef</c> only, so tooling does not depend on the Host.</summary>
[ExcludeFromCodeCoverage]
public sealed class EpicCloudDbContextFactory : IDesignTimeDbContextFactory<EpicCloudDbContext>
{
    public EpicCloudDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<EpicCloudDbContext>().UseSqlite("Data Source=design.db;Foreign Keys=True").Options);
}
