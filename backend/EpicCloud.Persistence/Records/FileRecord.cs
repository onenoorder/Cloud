using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
namespace EpicCloud.Persistence.Records;

public sealed class FileRecord
{
    public Guid Id { get; set; }

    public Guid OwnerId { get; set; }

    public Guid FolderId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string NameNormalized { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string ContentType { get; set; } = string.Empty;

    public string ContentHash { get; set; } = string.Empty;

    public DateTimeOffset ModifiedAt { get; set; }
}
